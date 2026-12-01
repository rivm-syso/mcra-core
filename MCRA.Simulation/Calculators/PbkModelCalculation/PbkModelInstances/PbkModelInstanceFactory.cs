using MCRA.Data.Compiled.Objects;
using MCRA.General.PbkModelDefinitions.PbkModelSpecifications;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances {
    public class PbkModelInstanceFactory {

        public static IPbkModelInstance Create(KineticModelInstance modelInstance) {
            var instance = modelInstance.ModelType switch {
                PbkModelType.DeSolve => new CosmosPbkModelInstance(modelInstance),
                PbkModelType.PBK_Chlorpyrifos_V1 => new DesolvePbkModelInstance(modelInstance),
                PbkModelType.EuroMix_Bisphenols_PBPK_model_V1 => new DesolvePbkModelInstance(modelInstance),
                PbkModelType.EuroMix_Bisphenols_PBPK_model_V2 => new DesolvePbkModelInstance(modelInstance),
                _ => new PbkModelInstance(modelInstance)
            };
            return instance;
        }
    }
}
