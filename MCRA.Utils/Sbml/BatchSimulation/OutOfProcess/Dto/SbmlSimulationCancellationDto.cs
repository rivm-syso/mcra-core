namespace MCRA.Utils.Sbml.BatchSimulation.OutOfProcess.Dto {
    /// <summary>
    /// Identifies the batch to cancel without affecting subsequent batches on the same worker.
    /// </summary>
    public sealed class SbmlSimulationCancellationDto {
        public long BatchId { get; set; }
    }
}
