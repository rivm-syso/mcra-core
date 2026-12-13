namespace MCRA.Simulation.OutputGeneration {
    public class PbkEndpointTimeSeriesRecord {
        public string EndpointCode { get; set; }
        public string EndpointName { get; set; }
        public string EndpointUnit { get; set; }
        public List<(double Time, double Value)> OutputTimeSeries { get; set; }
        public double? ReferenceValue { get; set; }
    }
}
