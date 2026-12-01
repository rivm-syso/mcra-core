using MCRA.Data.Compiled.Objects;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances {
    public class CosmosPbkModelInstance : DesolvePbkModelInstance {

        public CosmosPbkModelInstance(KineticModelInstance kineticModelInstance) : base(kineticModelInstance) {
            initializePartitionCoefficientCorrelations();
        }

        public override Dictionary<string, double> DrawParameters(bool useParameterVariability, IRandom random) {
            var result = base.DrawParameters(useParameterVariability, random);
            var nominalParameters = GetNominalParameters();
            var PCFatOriginal = nominalParameters["PCFat"];
            result["ResampledPCFat"] = result["PCFat"];
            result["PCFat"] = PCFatOriginal;
            return result;
        }

        /// <summary>
        /// In the nominal run the correlations for partition coefficients are set:
        /// log_aPoor = log(PCPoor/PCFat) idem for log_aRich, log_aLiver, log_aSkin, log_aSikn_sc
        /// In the uncertainty run this initialisation is skipped.
        /// In the dll based on the correlations, partition coefficients for PCPoor, PCRich,
        /// PCLiver, PCSkin and PCSkin_sc are calculated as follows:
        /// PCPoor = exp(log_aPoor)*ResampledPCFat (reverse calculation) etc
        /// </summary>
        private void initializePartitionCoefficientCorrelations() {
            if (!_parameterModels.ContainsKey("log_aPoor")) {
                var value = Math.Log(_parameterModels["PCPoor"].GetNominalValue() / _parameterModels["PCFat"].GetNominalValue());
                _parameterModels["log_aPoor"] = new PbkParameterModel(value);
            }

            if (!_parameterModels.ContainsKey("log_aRich")) {
                var value = Math.Log(_parameterModels["PCRich"].GetNominalValue() / _parameterModels["PCFat"].GetNominalValue());
                _parameterModels["log_aRich"] = new PbkParameterModel(value);
            }

            if (!_parameterModels.ContainsKey("log_aLiver")) {
                var value = Math.Log(_parameterModels["PCLiver"].GetNominalValue() / _parameterModels["PCFat"].GetNominalValue());
                _parameterModels["log_aLiver"] = new PbkParameterModel(value);
            }

            if (!_parameterModels.ContainsKey("log_aSkin")) {
                var value = Math.Log(_parameterModels["PCSkin"].GetNominalValue() / _parameterModels["PCFat"].GetNominalValue());
                _parameterModels["log_aSkin"] = new PbkParameterModel(value);
            }

            if (!_parameterModels.ContainsKey("log_aSkin_sc")) {
                var value = Math.Log(_parameterModels["PCSkin_sc"].GetNominalValue() / _parameterModels["PCFat"].GetNominalValue());
                _parameterModels["log_aSkin_sc"] = new PbkParameterModel(value);
            }
        }
    }
}
