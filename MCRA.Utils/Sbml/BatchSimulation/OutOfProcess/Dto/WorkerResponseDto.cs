namespace MCRA.Utils.Sbml.BatchSimulation.OutOfProcess.Dto {

    /// <summary>
    /// Response/progress envelope for the out-of-process RoadRunner worker's "/initialize" and "/simulate"
    /// endpoints. For "/simulate" holds one entry per job in the submitted, in the same order.
    /// </summary>
    public sealed class WorkerResponseDto {

        public string Type { get; set; }

        public int ProtocolVersion { get; set; }

        /// <summary>The batch that produced a streamed progress message.</summary>
        public long BatchId { get; set; }

        /// <summary>Zero-based index of a successfully completed job for Type == "progress".</summary>
        public int? JobIndex { get; set; }

        /// <summary>
        /// Used for "error" responses that relate to a single job rather than the whole batch.
        /// </summary>
        public string JobId { get; set; }

        public List<WorkerJobResultDto> Results { get; set; }

        public string Error { get; set; }
    }
}
