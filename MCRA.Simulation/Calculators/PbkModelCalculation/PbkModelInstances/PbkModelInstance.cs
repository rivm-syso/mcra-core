using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.General.PbkModelDefinitions.PbkModelSpecifications;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances {
    public class PbkModelInstance : IPbkModelInstance {

        protected readonly KineticModelInstance _instance;

        protected readonly Dictionary<string, PbkParameterModel> _parameterModels;

        public PbkModelInstance(KineticModelInstance kineticModelInstance) {
            _instance = kineticModelInstance;
            var parameterModels = new Dictionary<string, PbkParameterModel>();
            foreach (var parameter in _instance.KineticModelInstanceParameters.Values) {
                var model = new PbkParameterModel(
                    parameter.DistributionType,
                    parameter.Value,
                    parameter.CvVariability,
                    parameter.CvUncertainty
                );
                parameterModels[parameter.Parameter] = model;
            }
            _parameterModels = parameterModels;
        }

        public KineticModelInstance ModelInstance => _instance;

        public string Id => _instance.IdModelInstance;

        public string Name => _instance.Name;

        public IPbkModelSpecification KineticModelDefinition => _instance.KineticModelDefinition;

        public PbkModelType ModelType => _instance.ModelType;

        public Compound InputSubstance => _instance.InputSubstance;

        public List<Compound> OutputSubstances => _instance.Substances;

        public List<PbkModelSubstance> ModelSubstances => _instance.ModelSubstances;

        public bool IsHumanModel() {
            return _instance.IsHumanModel;
        }

        public Dictionary<string, double> GetNominalParameters() {
            var result = new Dictionary<string, double>();
            foreach (var parameter in KineticModelDefinition.GetParameters()) {
                if (_instance.KineticModelInstanceParameters.TryGetValue(parameter.Id, out var value)) {
                    result.Add(parameter.Id, value.Value);
                }
            }
            return result;
        }

        public virtual Dictionary<string, double> DrawParameters(
            bool useParameterVariability,
            IRandom random
        ) {
            var result = new Dictionary<string, double>();
            if (useParameterVariability) {
                foreach (var parameter in KineticModelDefinition.GetParameters()) {
                    if (_parameterModels.TryGetValue(parameter.Id, out var model)) {
                        result.Add(parameter.Id, model.Sample(random));
                    }
                }
            } else {
                foreach (var parameter in KineticModelDefinition.GetParameters()) {
                    if (_parameterModels.TryGetValue(parameter.Id, out var model)) {
                        result.Add(parameter.Id, model.GetNominalValue());
                    }
                }
            }
            return result;
        }

        public bool TryGetParameterValue(PbkModelParameterType parameterType, out double value) {
            return _instance.TryGetParameterValue(parameterType, out value);
        }

        public void ResampleParameters(IRandom random) {
            foreach (var parameterModel in _parameterModels) {
                parameterModel.Value.ResampleDistributionParameters(random);
            }
        }
    }
}
