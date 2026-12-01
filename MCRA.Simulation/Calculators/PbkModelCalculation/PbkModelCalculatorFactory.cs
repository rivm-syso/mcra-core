using MCRA.General;
using MCRA.General.PbkModelDefinitions.PbkModelSpecifications;
using MCRA.Simulation.Calculators.PbkModelCalculation.DesolvePbkModelCalculators;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using MCRA.Simulation.Calculators.PbkModelCalculation.SbmlModelCalculation;

namespace MCRA.Simulation.Calculators.PbkModelCalculation {
    public class PbkModelCalculatorFactory {

        public static IPbkModelCalculator Create(
            IPbkModelInstance modelInstance,
            PbkSimulationSettings simulationSettings,
            Dictionary<ExposureRoute, double> fallbackAbsorptionFactors
        ) {
            IPbkModelCalculator result = modelInstance.ModelType switch {
                PbkModelType.DeSolve => new DesolvePbkModelCalculator(modelInstance as CosmosPbkModelInstance, simulationSettings, fallbackAbsorptionFactors),
                PbkModelType.EuroMix_Bisphenols_PBPK_model_V1 => new KarrerKineticModelCalculator(modelInstance as DesolvePbkModelInstance, simulationSettings, fallbackAbsorptionFactors),
                PbkModelType.EuroMix_Bisphenols_PBPK_model_V2 => new KarrerReImplementedKineticModelCalculator(modelInstance as DesolvePbkModelInstance, simulationSettings, fallbackAbsorptionFactors),
                PbkModelType.PBK_Chlorpyrifos_V1 => new ChlorpyrifosPbkModelCalculator(modelInstance as DesolvePbkModelInstance, simulationSettings, fallbackAbsorptionFactors),
                PbkModelType.SBML => new SbmlPbkModelCalculator(modelInstance, simulationSettings, fallbackAbsorptionFactors),
                _ => throw new Exception($"No calculator for PBK model [{modelInstance.KineticModelDefinition.Id}]."),
            };
            return result;
        }
    }
}
