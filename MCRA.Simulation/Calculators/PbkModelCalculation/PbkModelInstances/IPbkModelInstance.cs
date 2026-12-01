using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.General.PbkModelDefinitions.PbkModelSpecifications;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances {
    public interface IPbkModelInstance {

        public string Id { get; }

        public string Name { get; }

        public IPbkModelSpecification KineticModelDefinition { get; }

        public PbkModelType ModelType { get; }

        public bool IsHumanModel();

        /// <summary>
        /// TODO: check uses
        /// </summary>
        public Compound InputSubstance { get; }

        /// <summary>
        /// TODO: check uses
        /// </summary>
        public List<Compound> OutputSubstances { get; }

        /// <summary>
        /// TODO: check uses / refactor
        /// </summary>
        public List<PbkModelSubstance> ModelSubstances { get; }

        public Dictionary<string, double> DrawParameters(bool useParameterVariability, IRandom random);

        public Dictionary<string, double> GetNominalParameters();

        /// <summary>
        /// TODO: reconsider what this function should do: get nominal value?
        /// </summary>
        public bool TryGetParameterValue(PbkModelParameterType parameterType, out double value);

        public void ResampleParameters(IRandom random);

    }
}
