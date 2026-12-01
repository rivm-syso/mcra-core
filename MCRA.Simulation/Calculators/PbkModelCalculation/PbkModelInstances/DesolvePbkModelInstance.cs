using MCRA.Data.Compiled.Objects;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances {
    public class DesolvePbkModelInstance : PbkModelInstance {

        public DesolvePbkModelInstance(KineticModelInstance kineticModelInstance) : base(kineticModelInstance) {
        }

        public override Dictionary<string, double> DrawParameters(bool useParameterVariability, IRandom random) {
            var result = new Dictionary<string, double>();
            if (useParameterVariability) {
                foreach (var parameter in KineticModelDefinition.GetParameters()) {
                    if (_parameterModels.TryGetValue(parameter.Id, out var model)) {
                        result.Add(parameter.Id, model.Sample(random));
                    } else if (!parameter.IsInternalParameter) {
                        throw new Exception($"PBK model parameter [{parameter.Id}] not found in PBK model instance for model [{_instance.IdModelInstance}].");
                    } else {
                        result.Add(parameter.Id, 0D);
                    }
                }
            } else {
                foreach (var parameter in KineticModelDefinition.GetParameters()) {
                    if (_parameterModels.TryGetValue(parameter.Id, out var model)) {
                        result.Add(parameter.Id, model.GetNominalValue());
                    } else if (!parameter.IsInternalParameter) {
                        throw new Exception($"PBK model parameter [{parameter.Id}] not found in PBK model instance for model [{_instance.IdModelInstance}].");
                    } else {
                        result.Add(parameter.Id, 0D);
                    }
                }
            }
            return result;
        }
    }
}
