using MCRA.General;
using MCRA.General.PbkModelDefinitions.PbkModelSpecifications.DeSolve;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.DesolvePbkModelCalculators {
    public sealed class ChlorpyrifosPbkModelCalculator : DesolvePbkModelCalculator {

        public ChlorpyrifosPbkModelCalculator(
            DesolvePbkModelInstance modelInstance,
            PbkSimulationSettings simulationSettings,
            Dictionary<ExposureRoute, double> absorptionFactors = null
        ) : base(modelInstance, simulationSettings, absorptionFactors) {
        }

        protected override double getRelativeCompartmentWeight(
            DeSolvePbkModelOutputSpecification outputSpecification,
            IDictionary<string, double> parameters
        ) {
            var factor = 1D;
            if (outputSpecification.IdCompartment == "O_CS") {
                factor = 0.746 - parameters["VFc"] - parameters["VMc"];
            } else if (outputSpecification.IdCompartment == "O_CR") {
                factor = 0.09 - parameters["VLc"] - parameters["VLuc"] - parameters["VKc"] - parameters["VHc"] - parameters["VUc"] - parameters["VBrc"];
            } else {
                foreach (var scalingFactor in outputSpecification.ScalingFactors) {
                    factor *= parameters[scalingFactor];
                }
            }
            foreach (var multiplicationFactor in outputSpecification.MultiplicationFactors) {
                factor *= multiplicationFactor;
            }
            return factor;
        }
    }
}
