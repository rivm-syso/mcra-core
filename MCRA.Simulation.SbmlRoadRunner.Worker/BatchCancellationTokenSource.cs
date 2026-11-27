namespace MCRA.Simulation.SbmlRoadRunner.Worker;

/// <summary>
/// Provides cancellation tokens for sequential simulation batches and remembers cancellation
/// requests that arrive before their corresponding batch starts.
/// </summary>
internal sealed class BatchCancellationTokenSource : IDisposable {

    private readonly Lock _lock = new();
    private CancellationTokenSource _source = new();
    private long _activeBatchId;
    private long _cancelledThroughBatchId;

    /// <summary>
    /// Creates a cancellation token for the batch. Only one batch may be active at a time.
    /// </summary>
    public CancellationToken StartBatch(long batchId) {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchId);

        lock (_lock) {
            _source.Dispose();
            _source = new CancellationTokenSource();
            _activeBatchId = batchId;

            if (_cancelledThroughBatchId >= batchId) {
                _source.Cancel();
            }

            return _source.Token;
        }
    }

    /// <summary>
    /// Cancels the specified batch and any older batch. The request is retained when the batch
    /// has not started yet.
    /// </summary>
    public void Cancel(long batchId) {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchId);

        lock (_lock) {
            _cancelledThroughBatchId = Math.Max(_cancelledThroughBatchId, batchId);
            if (_activeBatchId > 0 && _activeBatchId <= _cancelledThroughBatchId) {
                _source.Cancel();
            }
        }
    }

    public void Dispose() {
        lock (_lock) {
            _source.Dispose();
        }
    }
}
