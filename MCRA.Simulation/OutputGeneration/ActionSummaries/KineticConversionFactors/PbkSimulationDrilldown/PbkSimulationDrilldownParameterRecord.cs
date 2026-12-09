using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace MCRA.Simulation.OutputGeneration {

    public class PbkSimulationDrilldownParameterRecord {

        [Description("Identifier of the parameter.")]
        [DisplayName("Parameter code")]
        public string ParameterCode { get; set; }

        [Description("Parameter name/description.")]
        [DisplayName("Description")]
        public string ParameterDescription { get; set; }

        [Description("Parameter value.")]
        [DisplayName("Value")]
        [DisplayFormat(DataFormatString = "{0:G5}")]
        public double? Value { get; set; }

        [Description("Unit")]
        [DisplayName("Unit")]
        public string Unit { get; set; }

    }
}
