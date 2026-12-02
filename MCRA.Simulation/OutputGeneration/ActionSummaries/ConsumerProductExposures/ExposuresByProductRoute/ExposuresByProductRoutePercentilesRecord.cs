using System.ComponentModel;

namespace MCRA.Simulation.OutputGeneration.Generic.ExternalExposures.ExposuresByProductRoute {
    public sealed class ExposuresByProductRoutePercentilesRecord : BoxPlotChartRecord {

        [Description("Exposure route")]
        [DisplayName("Exposure route")]
        public string ExposureRoute { get; set; }

        [Description("Product name")]
        [DisplayName("Product name")]
        public string ProductName { get; set; }

        [Description("Product code")]
        [DisplayName("Product code")]
        public string ProductCode { get; set; }

        public override string GetLabel() {
            return ProductName;
       }
    }
}
