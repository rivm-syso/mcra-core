using MCRA.Utils.ProgressReporting;

namespace MCRA.Utils.Sbml.BatchSimulation {
    public class SbmlBatchSimulationRunner {

        private readonly Func<RoadRunnerWorkerProxyType, string, IRoadRunnerWorkerProxy> _createProxy;

        public SbmlBatchSimulationRunner() {
        }

        public SbmlBatchSimulationRunner(Func<RoadRunnerWorkerProxyType, string, IRoadRunnerWorkerProxy> createProxy) {
            _createProxy = createProxy;
        }

        /// <summary>
        /// Runs jobs across worker partitions and reports the percentage of successfully simulated
        /// jobs as a single sub-state of <paramref name="progressState"/>. Job completion
        /// notifications are deduplicated across worker retries and serialized across partitions.
        /// </summary>
        public List<SbmlSimulationJobResult> Compute(
            string filename,
            List<SbmlSimulationJob> jobs,
            RoadRunnerWorkerProxyType proxyType,
            ProgressState progressState = null,
            int maxParallelWorkers = 10,
            bool showConsoleWindow = false,
            bool extensiveConsoleLogging = false,
            int restartAttempts = 1
        ) {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxParallelWorkers);
            var cancellationToken = progressState?.CancellationToken ?? default;
            cancellationToken.ThrowIfCancellationRequested();
            progressState?.Update(0);
            if (jobs.Count == 0) {
                progressState?.MarkCompleted();
                return [];
            }

            // Track input indices rather than job IDs: updates remain local to this Compute call,
            // and repeated notifications from a restarted worker never count a job twice.
            var completedJobs = new HashSet<int>();
            var progressLock = new Lock();
            void jobCompleted(int jobIndex) {
                lock (progressLock) {
                    if (!cancellationToken.IsCancellationRequested && completedJobs.Add(jobIndex)) {
                        progressState?.Update(100D * completedJobs.Count / jobs.Count);
                    }
                }
            }

            var workerCount = Math.Min(jobs.Count, maxParallelWorkers);
            var proxyFactory = new RoadRunnerWorkerProxyFactory(
                workerCount: workerCount,
                showConsoleWindow: showConsoleWindow,
                extensiveConsoleLogging: extensiveConsoleLogging,
                restartAttempts: restartAttempts
            );

            // Create at most one worker proxy per unit of work, but never more than the number of
            // workers recommended by the factory, so the total workload (e.g. all individuals) is
            // divided over the configured number of workers/processes.
            var proxies = new List<IRoadRunnerWorkerProxy>(workerCount);
            try {
                for (var w = 0; w < workerCount; w++) {
                    proxies.Add((_createProxy ?? proxyFactory.Create)(proxyType, filename));
                }

                // Partition the work round-robin across the proxies: each proxy processes its own
                // slice of individuals sequentially, while the slices run concurrently with each other.
                var outputs = new SbmlSimulationJobResult[jobs.Count];
                var partitionTasks = new Task[proxies.Count];
                for (var w = 0; w < proxies.Count; w++) {
                    var proxy = proxies[w];
                    var startIndex = w;
                    partitionTasks[w] = runPartitionAsync(
                        proxy,
                        startIndex,
                        proxies.Count,
                        jobs,
                        outputs,
                        cancellationToken,
                        jobCompleted
                    );
                }
                Task.WhenAll(partitionTasks).GetAwaiter().GetResult();

                var result = outputs.ToList();
                return result;
            } catch (Exception ex) {
                var appendMessage = string.Empty;
                if (ex.Data.Contains("JobId")) {
                    var jobId = ex.Data["JobId"];
                    appendMessage = $" for job {jobId})";
                }
                throw new InvalidOperationException($"SBML model simulation failed{appendMessage}.", ex);
            } finally {
                foreach (var proxy in proxies) {
                    proxy.Dispose();
                }

                progressState?.Update(100);
            }
        }

        private static async Task runPartitionAsync(
            IRoadRunnerWorkerProxy proxy,
            int startIndex,
            int stride,
            List<SbmlSimulationJob> allJobs,
            SbmlSimulationJobResult[] outputs,
            CancellationToken cancellationToken,
            Action<int> jobCompleted
        ) {
            // Get jobs for partition
            var partitionJobs = new List<SbmlSimulationJob>();
            var indices = new List<int>();
            for (var i = startIndex; i < allJobs.Count; i += stride) {
                partitionJobs.Add(allJobs[i]);
                indices.Add(i);
            }

            // If no jobs were partitioned, then return
            if (partitionJobs.Count == 0) {
                return;
            }

            // Run partition jobs and collect results
            var results = await proxy.RunAsync(
                partitionJobs,
                cancellationToken,
                index => {
                    if (index >= 0 && index < indices.Count) {
                        jobCompleted(indices[index]);
                    }
                }
            ).ConfigureAwait(false);
            for (var j = 0; j < indices.Count; j++) {
                outputs[indices[j]] = results[j];
                // Ensure completion even if a progress notification was not received before
                // the final result (for either in-process or out-of-process workers).
                jobCompleted(indices[j]);
            }
        }
    }
}
