using System.ComponentModel.DataAnnotations;

namespace MCRA.Simulation.OutputGeneration {
    public class PbkSimulationOutputRecord {
        [Display(AutoGenerateField = false)]
        public string SimulationId { get; set; }
        [Display(AutoGenerateField = false)]
        public List<PbkEndpointTimeSeriesRecord> EndpointTimeSeries { get; set; } = [];
        [Display(AutoGenerateField = false)]
        public List<PbkSimulationInputExposureRecord> InputExposures { get; set; }
        [Display(AutoGenerateField = false)]
        public List<PbkSimulationDrilldownParameterRecord> Parameters { get; set; }
    }
}
