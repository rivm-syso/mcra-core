using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace MCRA.Simulation.OutputGeneration {
    public class PbkSimulationInputExposureRecord {
        [DisplayName("Exposure route")]
        [Description("Route of external exposure.")]
        public string ExposureRoute { get; set; }

        [DisplayName("External exposure")]
        [Description("External exposure for the input substance and route.")]
        [DisplayFormat(DataFormatString = "{0:G3}")]
        public double Exposure { get; set; }

        [DisplayName("Unit")]
        [Description("Unit of external exposure.")]
        public string Unit { get; set; }
    }
}
