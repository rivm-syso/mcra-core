using MCRA.General;

namespace MCRA.Simulation.OutputGeneration {

    public class PbkSimulationDrilldownRecord {

        public string SimulationId { get; set; }

        public double Dose { get; set; }

        public ExposureRoute DoseRoute { get; set; }

        public string SubstanceCode { get; set; }

        public string SubstanceName { get; set; }

        public List<PbkEndpointTimeSeriesRecord> EndpointTimeSeries { get; set; }

        public List<PbkSimulationDrilldownParameterRecord> Parameters { get; set; }

    }
}
