using MCRA.General;

namespace MCRA.Simulation.OutputGeneration {

    public class PbkSimulationDrilldownRecord : PbkSimulationOutputRecord {

        public double Dose { get; set; }

        public ExposureRoute DoseRoute { get; set; }

        public string SubstanceCode { get; set; }

        public string SubstanceName { get; set; }

    }
}
