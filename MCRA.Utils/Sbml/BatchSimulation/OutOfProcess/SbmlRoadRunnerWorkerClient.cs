using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MCRA.Utils.Sbml.BatchSimulation.OutOfProcess.Dto;

namespace MCRA.Utils.Sbml.BatchSimulation.OutOfProcess {

    /// <summary>
    /// Wraps a single, persistent out-of-process RoadRunner worker. A <see cref="SbmlRoadRunnerWorkerClient"/> is
    /// shared by the pool across many leases (potentially for different kinetic models and different
    /// users), so it re-initializes the worker with the requested model whenever it differs from the
    /// model that is currently loaded in the worker process.
    /// </summary>
    public sealed class SbmlRoadRunnerWorkerClient : IDisposable {

        /// <summary>
        /// This port is part of the safe range of user registered ports (1024 - 49151) and outside
        /// the Windows dynamic port range (49152 - 65535). The worker pool will assign ports starting 
        /// from this value and increment for each new worker.
        /// </summary>
        private const int FirstWorkerPort = 30000;
        private static int _nextWorkerPort = FirstWorkerPort;
        private static readonly JsonSerializerOptions JsonOptions = new() {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
        };
        private readonly Process _process;
        private readonly HttpClient _httpClient;
        private readonly string _workerDirectory;
        private readonly string _endpoint;
        private readonly StringBuilder _diagnostics = new();
        private readonly Lock _diagnosticsLock = new();
        private readonly SemaphoreSlim _gate = new(1, 1);
        private string _currentModelSignature;
        private long _nextBatchId;

        public SbmlRoadRunnerWorkerClient(
            bool showConsoleWindow,
            bool extensiveConsoleLogging
        ) {
            _workerDirectory = resolveWorkerDirectory();
            var port = Interlocked.Increment(ref _nextWorkerPort) - 1;
            var workerName = "MCRA.Simulation.SbmlRoadRunner.Worker";
            var isWindows = OperatingSystem.IsWindows();
            var startInfo = new ProcessStartInfo {
                FileName = isWindows ? Path.Combine(_workerDirectory, workerName + ".exe") : "dotnet",
                WorkingDirectory = _workerDirectory,
                UseShellExecute = isWindows && showConsoleWindow,
                WindowStyle = showConsoleWindow ? ProcessWindowStyle.Normal : ProcessWindowStyle.Hidden,
                CreateNoWindow = !showConsoleWindow
            };
            if (!showConsoleWindow) {
                // Drain both pipes asynchronously: otherwise verbose native/Python output can fill a
                // pipe and block the worker. Forward diagnostics to the host trace listeners and keep
                // a bounded tail for exceptions when the worker fails.
                startInfo.RedirectStandardOutput = true;
                startInfo.RedirectStandardError = true;
            }
            if (!isWindows) {
                if (!OperatingSystem.IsLinux()) {
                    throw new PlatformNotSupportedException("The RoadRunner worker is supported only on Windows and Linux.");
                }
                startInfo.ArgumentList.Add(Path.Combine(_workerDirectory, workerName + ".dll"));
            }
            startInfo.ArgumentList.Add(port.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add(Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture));
            startInfo.ArgumentList.Add(extensiveConsoleLogging.ToString());
            _process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start RoadRunner worker.");
            _process.EnableRaisingEvents = true;
            _process.Exited += (_, _) => Exited?.Invoke(this);
            if (!showConsoleWindow) {
                _process.OutputDataReceived += (_, e) => captureDiagnostic("stdout", e.Data);
                _process.ErrorDataReceived += (_, e) => captureDiagnostic("stderr", e.Data);
                _process.BeginOutputReadLine();
                _process.BeginErrorReadLine();
            }
            _endpoint = $"http://localhost:{port}";
            _httpClient = new HttpClient { BaseAddress = new Uri(_endpoint), Timeout = TimeSpan.FromMinutes(60) };
        }

        public event Action<SbmlRoadRunnerWorkerClient> Exited;

        public int ProcessId => _process.Id;

        public bool IsAlive {
            get {
                try { return !_process.HasExited; } catch (InvalidOperationException) { return false; }
            }
        }

        /// <summary>
        /// Runs a batch of simulation jobs on this worker in a single request, (re)initializing the
        /// worker with the given model first if it is not already the model currently loaded in the
        /// worker process. Access to the worker is serialized: only one initialize/simulate request is
        /// in flight at a time, since a single worker process can only usefully run one request at a
        /// time and may be shared by multiple concurrent leases from the pool.
        /// </summary>
        public async Task<List<WorkerJobResultDto>> RunAsync(
            SbmlSimulationBatchJobDto batch,
            SbmlSimulationInitializationDto init,
            CancellationToken cancellationToken,
            Action<int> jobCompleted = null
        ) {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try {
                if (_process.HasExited) {
                    throw new InvalidOperationException($"RoadRunner worker exited ({_process.ExitCode}).{getDiagnostics()}");
                }

                var signature = computeModelSignature(init);
                if (signature != _currentModelSignature) {
                    var ready = await sendInitializeWhenReady(init).ConfigureAwait(false);
                    if (ready.Type != "ready" || ready.ProtocolVersion != 1) {
                        throw new InvalidOperationException($"RoadRunner worker failed to initialize: {formatError(ready.Error)}");
                    }
                    _currentModelSignature = signature;
                }

                cancellationToken.ThrowIfCancellationRequested();
                batch.BatchId = ++_nextBatchId;
                batch.StreamProgress = jobCompleted != null;
                var cancellationRequest = Task.CompletedTask;
                var registration = cancellationToken.Register(() => cancellationRequest = OnCancellationRequested(batch.BatchId));
                try {
                    var response = await sendSimulationRequest(batch, jobCompleted, cancellationToken).ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                    if (response.Type == "cancelled") {
                        throw new OperationCanceledException("RoadRunner worker batch was cancelled.", cancellationToken);
                    }
                    if (response.Type != "result") {
                        throw new InvalidOperationException($"RoadRunner worker batch failed for {batch.Jobs.Count} job(s): {formatError(response.Error)}");
                    }
                    return response.Results ?? [];
                } catch (InvalidOperationException) when (cancellationToken.IsCancellationRequested) {
                    throw new OperationCanceledException(cancellationToken);
                } finally {
                    await registration.DisposeAsync().ConfigureAwait(false);
                    await cancellationRequest.ConfigureAwait(false);
                }
            } finally {
                _gate.Release();
            }
        }

        private async Task<WorkerResponseDto> sendSimulationRequest(
            SbmlSimulationBatchJobDto batch,
            Action<int> jobCompleted,
            CancellationToken cancellationToken
        ) {
            using var request = new HttpRequestMessage(HttpMethod.Post, "simulate") {
                Content = JsonContent.Create(batch, options: JsonOptions)
            };
            using var timeout = new CancellationTokenSource(_httpClient.Timeout);
            // Read headers immediately, rather than buffering the entire batch response before
            // delivering progress. Cancellation is sent to /cancel, never to this HTTP request.
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            using var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            var result = await readSimulationResponse(stream, batch.BatchId, batch.Jobs.Count, jobCompleted, cancellationToken, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || result.Type == "error") {
                throwWorkerError(result);
            }
            return result;
        }

        /// <summary>
        /// Reads the stream from the http request line by line, to process the progress message. 
        /// {"Type":"progress","BatchId":42,"JobIndex":0}
        /// {"Type":"progress","BatchId":42,"JobIndex":1}
        /// {"Type":"result","Results":[...]}
        /// </summary>
        public static async Task<WorkerResponseDto> readSimulationResponse(
            Stream stream,
            long batchId,
            int jobCount,
            Action<int> jobCompleted,
            CancellationToken cancellationToken,
            CancellationToken responseTimeoutToken = default
        ) {
            using var reader = new StreamReader(stream, leaveOpen: true);
            ExceptionDispatchInfo progressError = null;
            while (await reader.ReadLineAsync(responseTimeoutToken).ConfigureAwait(false) is { } line) {
                var message = JsonSerializer.Deserialize<WorkerResponseDto>(line, JsonOptions)
                    ?? throw new InvalidDataException("RoadRunner worker returned an empty stream message.");
                if (message.ProtocolVersion != 1) {
                    throw new InvalidDataException("RoadRunner worker returned an unsupported protocol version.");
                }
                if (message.Type != "progress") {
                    // Even a throwing progress subscriber must not release the worker while its
                    // simulation is still running. Defer the exception until the final response.
                    progressError?.Throw();
                    return message;
                }
                if (message.BatchId != batchId || message.JobIndex is not int index || index < 0 || index >= jobCount) {
                    continue;
                }
                if (progressError == null && !cancellationToken.IsCancellationRequested) {
                    try {
                        jobCompleted?.Invoke(index);
                    } catch (Exception ex) {
                        progressError = ExceptionDispatchInfo.Capture(ex);
                    }
                }
            }
            throw new InvalidDataException("RoadRunner worker progress stream ended without a final response.");
        }

        private async Task OnCancellationRequested(long batchId) {
            try {
                await sendRequest<WorkerResponseDto>("cancel", new SbmlSimulationCancellationDto {
                    BatchId = batchId
                }).ConfigureAwait(false);
            } catch (Exception ex) {
                // Cancellation callbacks must not throw into the host's CancellationTokenSource.
                captureDiagnostic("cancel", $"Failed to cancel batch {batchId}: {ex.Message}");
            }
        }

        private void captureDiagnostic(string stream, string line) {
            if (line == null) return;
            var message = $"[SBML worker {_process.Id} {stream}] {line}";
            Trace.WriteLine(message);
            lock (_diagnosticsLock) {
                _diagnostics.AppendLine(message);
                if (_diagnostics.Length > 16_000) { 
                    _diagnostics.Remove(0, _diagnostics.Length - 16_000); 
                }
            }
        }

        private string getDiagnostics() {
            lock (_diagnosticsLock) return _diagnostics.ToString();
        }

        /// <summary>
        /// Resolves the build output directory for the stand-alone SbmlRoadrunnerWorker executable.
        /// The worker's output should live next to this project's own output, under the subfolder SbmlRoadrunnerWorker.<Configuration>".
        /// </summary>
        private static string resolveWorkerDirectory() {
            const string workerProjectName = "MCRA.Simulation.SbmlRoadRunner.Worker";
            const string workerDllName = workerProjectName + ".dll";

            // AppContext.BaseDirectory is this project's own "bin\<Configuration>\" output folder.
            var ownBinDirectory = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var configurationName = ownBinDirectory.Name;

            var workerDirectory = Path.Combine(ownBinDirectory.FullName, "SbmlRoadrunnerWorker");
            if (!File.Exists(Path.Combine(workerDirectory, workerDllName))) {
                throw new FileNotFoundException(
                    $"Could not find {workerDllName} in '{workerDirectory}'. Make sure the {workerProjectName} " +
                    $"project has been built with the '{configurationName}' configuration.",
                    workerDllName
                );
            }
            return workerDirectory;
        }

        private async Task<TResponse> sendRequest<TResponse>(string endpoint, object request) {
            using var response = await _httpClient.PostAsJsonAsync(endpoint, request, JsonOptions).ConfigureAwait(false);
            var payload = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var result = JsonSerializer.Deserialize<TResponse>(payload, JsonOptions)
                ?? throw new InvalidDataException("RoadRunner worker returned an empty response.");
            if (!response.IsSuccessStatusCode && result is WorkerResponseDto workerResponse) {
                throwWorkerError(workerResponse);
            }
            return result;
        }

        private void throwWorkerError(WorkerResponseDto response) {
            var exception = new InvalidOperationException($"RoadRunner worker request failed: {formatError(response.Error)}");
            if (!string.IsNullOrWhiteSpace(response.JobId)) {
                exception.Data["JobId"] = response.JobId;
            }
            throw exception;
        }

        private string formatError(string error) => string.IsNullOrWhiteSpace(error)
            ? $"No error details were returned by the worker.{Environment.NewLine}{getDiagnostics()}"
            : $"{error}{Environment.NewLine}{getDiagnostics()}";

        private static string computeModelSignature(SbmlSimulationInitializationDto init) {
            return init.ModelFileName;
        }

        private async Task<WorkerResponseDto> sendInitializeWhenReady(SbmlSimulationInitializationDto initialization) {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (true) {
                if (_process.HasExited) {
                    throw new InvalidOperationException($"RoadRunner worker exited ({_process.ExitCode}).{getDiagnostics()}");
                }
                try {
                    return await sendRequest<WorkerResponseDto>("initialize", initialization).ConfigureAwait(false);
                } catch (HttpRequestException) when (DateTime.UtcNow < deadline) {
                    await Task.Delay(100).ConfigureAwait(false);
                }
            }
        }

        public void Dispose() {
            try {
                if (!_process.WaitForExit(2000)) {
                    _process.Kill(true);
                }
            } catch { }
            try { _process.Dispose(); } catch { }
            try { _httpClient.Dispose(); } catch { }
            _gate.Dispose();
        }
    }
}
