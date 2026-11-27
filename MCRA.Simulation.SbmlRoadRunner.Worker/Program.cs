using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using MCRA.Utils.Sbml.BatchSimulation.OutOfProcess.Dto;
using MCRA.Utils.Sbml.Simulation;

namespace MCRA.Simulation.SbmlRoadRunner.Worker;

/// <summary>
/// Important: keep the Main and the static Program class in the traditional namespace and not as new top-level statements,
/// to avoid conflicts with other top-level Program.cs definitions, since this assembly can be imported in external projects.
/// </summary>
internal static class Program {

    public static async Task Main(string[] args) {
        try {
            var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            var confBuilder = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", false, true)
                .AddJsonFile($"appsettings.{env}.json", true, true)
                .AddJsonFile($"appsettings.user.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.user.{env}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables();
            var config = confBuilder.Build();

            // The first numeric argument overrides the configured application URL (used by the worker pool).
            // When no port is supplied, ASP.NET Core reads the listen URL from standard configuration:
            // "Urls" in appsettings.json (default http://localhost:30000), the ASPNETCORE_URLS environment
            // variable, or the --urls command-line argument. This allows the URL to be configured from
            // outside the application, for example per environment or in a container.
            var portArgument = args.FirstOrDefault(a => int.TryParse(a, out var value) && value is > 0 and <= 65535);
            var ownerPidArgument = args.SkipWhile(a => a != portArgument).Skip(1).FirstOrDefault();
            var ownerStartTimeArgument = args.SkipWhile(a => a != portArgument).Skip(2).FirstOrDefault();
            var extensiveConsoleLoggingArgument = args.SkipWhile(a => a != portArgument).Skip(3).FirstOrDefault();
            var hostArgs = args.Where(a => a != portArgument && a != ownerPidArgument && a != ownerStartTimeArgument && a != extensiveConsoleLoggingArgument).ToArray();
            var extensiveConsoleLogging = bool.TryParse(extensiveConsoleLoggingArgument, out var parsedLogging) && parsedLogging;

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = hostArgs });

            if (int.TryParse(portArgument, out var requestedPort)) {
                var baseUrl = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
                if (string.IsNullOrWhiteSpace(baseUrl)) {
                    baseUrl = config.GetValue<string>("Urls");
                }
                builder.WebHost.UseUrls(buildWorkerUrl(baseUrl, requestedPort));
            }

            JsonSerializerOptions JsonOptions = new() {
                PropertyNameCaseInsensitive = true,
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
            };

            // Add services to the container.
            builder.Services.AddOptions();
            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            var app = builder.Build();

            // The worker is owned by the MCRA process that launched it. This also covers abrupt
            // console closure, where the owner's normal shutdown callbacks may not complete.
            if (int.TryParse(ownerPidArgument, out var ownerPid) &&
                long.TryParse(ownerStartTimeArgument, out var ownerStartTimeTicks)) {
                _ = monitorOwnerAsync(ownerPid, ownerStartTimeTicks, app.Lifetime);
            }

            // Set python path
            var pythonPath = config.GetValue<string>("PythonPath");
            Environment.SetEnvironmentVariable("PYTHONNET_PYDLL", pythonPath);

            SbmlModelRunner runner = null;
            var gate = new SemaphoreSlim(1, 1);
            using var batchCancellation = new BatchCancellationTokenSource();
            app.MapPost("/cancel", (SbmlSimulationCancellationDto cancellation) => {
                if (cancellation == null || cancellation.BatchId <= 0) {
                    return Results.Json(new WorkerResponseDto {
                        Type = "error",
                        ProtocolVersion = 1,
                        Error = "Expected a cancellation request with a positive batch ID."
                    }, JsonOptions, statusCode: 400);
                }
                // Remember cancellation can arrive even before /simulate
                batchCancellation.Cancel(cancellation.BatchId);
                return Results.Json(new WorkerResponseDto { Type = "cancelled", ProtocolVersion = 1 }, JsonOptions);
            });

            app.MapPost("/initialize", (SbmlSimulationInitializationDto init) => {
                try {
                    bool interactive = config.GetValue<bool>("InteractiveMode");
                    if (interactive) {
                        Console.WriteLine("Interactive mode - start of execution halted, press enter to continue...");
                        Console.ReadKey();
                        Console.WriteLine();
                    }

                    if (init == null || init.Type != "initialize") {
                        throw new InvalidDataException("Expected initialize request.");
                    }
                    if (string.IsNullOrEmpty(init.ModelFileContent)) {
                        throw new InvalidDataException($"No SBML model content supplied (ModelFileName: '{init.ModelFileName}').");
                    }
                    gate.Wait();
                    if (extensiveConsoleLogging) {
                        Console.Error.WriteLine($"Worker process {Environment.ProcessId} starting up with model '{init.ModelFileName}'...");
                    }
                    try {
                        runner = new SbmlModelRunner();
                        runner.LoadModelFromXmlString(init.ModelFileContent);
                    } finally {
                        gate.Release();
                    }
                    return Results.Json(new WorkerResponseDto { Type = "ready", ProtocolVersion = 1 }, JsonOptions);
                } catch (Exception ex) {
                    return Results.Json(new WorkerResponseDto { Type = "error", ProtocolVersion = 1, Error = ex.ToString() }, JsonOptions, statusCode: 500);
                }
            });

            app.MapPost("/simulate", async (SbmlSimulationBatchJobDto batch, HttpContext context) => {
                await gate.WaitAsync().ConfigureAwait(false);
                try {
                    if (runner == null) {
                        throw new InvalidOperationException("Worker has not been initialized.");
                    }
                    if (batch == null || batch.Type != "simulate") {
                        throw new InvalidDataException("Expected simulate request.");
                    }
                    if (batch.BatchId <= 0) {
                        throw new InvalidDataException("Expected a simulate request with a positive batch ID.");
                    }
                    var cancellationToken = batchCancellation.StartBatch(batch.BatchId);
                    if (extensiveConsoleLogging) {
                        Console.Error.WriteLine($"Worker process {Environment.ProcessId} running batch of {batch.Jobs.Count} simulation(s)");
                    }

                    var results = new List<WorkerJobResultDto>(batch.Jobs.Count);
                    for (int jobIndex = 0; jobIndex < batch.Jobs.Count; jobIndex++) {
                        if (cancellationToken.IsCancellationRequested) {
                            if (extensiveConsoleLogging) {
                                Console.Error.WriteLine($"Worker process {Environment.ProcessId} has been cancelled " +
                                    $"for batch {batch.BatchId} before job {jobIndex + 1} of {batch.Jobs.Count}");
                            }
                            return await respond(new WorkerResponseDto {
                                Type = "cancelled",
                                ProtocolVersion = 1
                            }, JsonOptions, context).ConfigureAwait(false);
                        }
                        var job = batch.Jobs[jobIndex];
                        if (extensiveConsoleLogging) {
                            Console.WriteLine($"Worker process {Environment.ProcessId} running simulation: {job.JobId}");
                        }
                        try {
                            var output = runner.Run(
                                job.Events
                                    .Select(r => new SbmlSimulationEvent() {
                                        Id = r.Id,
                                        Kind = r.Kind,
                                        Target = r.Target,
                                        Time = r.Time,
                                        Interval = r.Interval,
                                        TimeEnd = r.TimeEnd,
                                        Value = r.Value,
                                        Adjustment = r.Adjustment
                                    })
                                    .ToList(),
                                job.Parameters,
                                job.OutputStates,
                                job.OutputTimeSeries,
                                job.Duration,
                                job.Steps
                            );
                            var res = new WorkerJobResultDto() {
                                JobId = job.JobId,
                                Result = new SbmlSimulationResultDto {
                                    OutputStates = output.OutputStates,
                                    OutputTimeSeries = output.OutputTimeSeries,
                                    Time = output.Time
                                }
                            };
                            results.Add(res);
                        } catch (Exception ex) {
                            var res = new WorkerJobResultDto() {
                                JobId = job.JobId,
                                Error = ex.Message
                            };
                            results.Add(res);
                        }
                        if (batch.StreamProgress && results[^1].Error == null) {
                            await respond(new WorkerResponseDto {
                                Type = "progress",
                                ProtocolVersion = 1,
                                BatchId = batch.BatchId,
                                JobIndex = jobIndex,
                                JobId = job.JobId
                            }, JsonOptions, context).ConfigureAwait(false);
                        }
                    }

                    if (cancellationToken.IsCancellationRequested) {
                        return await respond(new WorkerResponseDto {
                            Type = "cancelled",
                            ProtocolVersion = 1
                        }, JsonOptions, context).ConfigureAwait(false);
                    }
                    var type = results.Any(r => r.Error != null) ? "error" : "result";
                    var statusCode = type == "error" ? 500 : 200;
                    var msg = results.FirstOrDefault(r => r.Error != null)?.Error;
                    var jobId = results.FirstOrDefault(r => r.Error != null)?.JobId;
                    return await respond(new WorkerResponseDto {
                        Type = type,
                        ProtocolVersion = 1,
                        JobId = jobId,
                        Error = msg,
                        Results = results
                    }, JsonOptions, context, statusCode).ConfigureAwait(false);
                } catch (Exception ex) {
                    return await respond(new WorkerResponseDto {
                        Type = "error",
                        ProtocolVersion = 1,
                        Error = ex.Message,
                    }, JsonOptions, context, 500).ConfigureAwait(false);
                } finally {
                    gate.Release();
                }
            });

            //use HTTPS in a non-development environment
            if (config.GetValue<bool>("UseHttpsRedirection")) {
                app.UseHttpsRedirection();
            }
            app.MapControllers();

            app.Run();
        } catch (Exception ex) {
            Console.Error.WriteLine($"Worker process {Environment.ProcessId} exiting with error: {ex.Message}");
            Console.Error.WriteLine(ex.StackTrace);
            throw;
        }
    }

    private static async Task<IResult> respond(
        WorkerResponseDto response, 
        JsonSerializerOptions JsonOptions, 
        HttpContext context, 
        int statusCode = 200
    ) {
        // Each JSON object occupies one line. Once streaming starts, the final
        // envelope's Type/Error carries any simulation failure.
        if (!context.Response.HasStarted) {
            context.Response.ContentType = "application/x-ndjson";
            context.Response.StatusCode = statusCode;
        }
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions) + "\n").ConfigureAwait(false);
        await context.Response.Body.FlushAsync().ConfigureAwait(false);
        return Results.Empty;
    }

    /// <summary>
    /// Builds the URL on which a worker managed by the worker pool listens. The configured base URL
    /// determines the scheme and host; the port is assigned by the worker pool.
    /// </summary>
    private static string buildWorkerUrl(string baseUrl, int port) {
        const string defaultBaseUrl = "http://localhost:30000";
        var firstUrl = (baseUrl ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();
        if (string.IsNullOrWhiteSpace(firstUrl)) {
            firstUrl = defaultBaseUrl;
        }
        var uriBuilder = new UriBuilder(firstUrl) {
            Port = port
        };
        return uriBuilder.Uri.GetLeftPart(UriPartial.Authority);
    }

    private static async Task monitorOwnerAsync(
        int ownerPid,
        long ownerStartTimeTicks,
        IHostApplicationLifetime lifetime
    ) {
        while (!lifetime.ApplicationStopping.IsCancellationRequested) {
            if (!isOwnerAlive(ownerPid, ownerStartTimeTicks)) {
                lifetime.StopApplication();
                return;
            }
            try {
                await Task.Delay(TimeSpan.FromSeconds(2), lifetime.ApplicationStopping).ConfigureAwait(false);
            } catch (OperationCanceledException) when (lifetime.ApplicationStopping.IsCancellationRequested) {
                return;
            }
        }
    }

    private static bool isOwnerAlive(int ownerPid, long ownerStartTimeTicks) {
        try {
            using var owner = System.Diagnostics.Process.GetProcessById(ownerPid);
            if (owner.HasExited) {
                return false;
            }

            // Process start times can be rounded to the OS clock's resolution, so an exact
            // tick comparison can incorrectly identify the live owner as a recycled PID.
            var actualStartTimeTicks = owner.StartTime.ToUniversalTime().Ticks;
            return Math.Abs(actualStartTimeTicks - ownerStartTimeTicks) <= TimeSpan.TicksPerSecond;
        } catch (ArgumentException) {
            return false;
        } catch (InvalidOperationException) {
            return false;
        } catch (Win32Exception) {
            // If the process exists but its metadata cannot be read, do not terminate a worker
            // based on an inconclusive owner check.
            return true;
        } catch (UnauthorizedAccessException) {
            return true;
        }
    }
}
