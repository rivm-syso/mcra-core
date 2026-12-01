using MCRA.Simulation.Action;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;

namespace MCRA.Simulation.Actions.PbkModels {
    public class PbkModelsOutputData : IModuleOutputData {
        public ICollection<IPbkModelInstance> PbkModelInstances { get; set; }
        public IModuleOutputData Copy() {
            return new PbkModelsOutputData() {
                PbkModelInstances = PbkModelInstances,
            };
        }
    }
}

