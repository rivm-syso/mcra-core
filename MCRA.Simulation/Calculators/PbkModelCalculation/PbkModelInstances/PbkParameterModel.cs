using MCRA.General;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances {

    /// <summary>
    /// Parameter model defined by a distribution type, a nominal value, a cv for variability
    /// and a cv for uncertainty. A missing (null) cv implies no variability/uncertainty.
    /// </summary>
    public sealed class PbkParameterModel {

        private readonly PbkModelParameterDistributionType _distributionType;
        private readonly double _originalNominalValue;
        private readonly double? _cvVariability;
        private readonly double? _cvUncertainty;

        private double _nominalValue;
        private Distribution _variabilityDistribution;

        public PbkParameterModel(double nominalValue)
            : this(PbkModelParameterDistributionType.Deterministic, nominalValue, null, null) {
        }

        public PbkParameterModel(
            PbkModelParameterDistributionType distributionType,
            double nominalValue,
            double? cvVariability,
            double? cvUncertainty
        ) {
            _distributionType = distributionType;
            _originalNominalValue = nominalValue;
            _cvVariability = cvVariability;
            _cvUncertainty = cvUncertainty;
            _nominalValue = nominalValue;
            try {
                _variabilityDistribution = createVariabilityDistribution(nominalValue);
            } catch (Exception ex) {
                throw new Exception($"Failed to create [{distributionType}] parameter model: {ex.Message}");
            }
        }

        private bool IsStochasticType => _distributionType != PbkModelParameterDistributionType.Deterministic
            && _distributionType != PbkModelParameterDistributionType.Unspecified;

        public bool HasVariability => IsStochasticType && _cvVariability.HasValue;

        public bool HasUncertainty => IsStochasticType && _cvUncertainty.HasValue;

        public double GetNominalValue() {
            return _nominalValue;
        }

        public double Sample(IRandom random) {
            return _variabilityDistribution?.Draw(random) ?? _nominalValue;
        }

        /// <summary>
        /// Draws a new nominal value from the uncertainty distribution (based on the original
        /// nominal value and cv uncertainty), and rebuilds the variability distribution
        /// around the new nominal value.
        /// </summary>
        public void ResampleDistributionParameters(IRandom random) {
            if (!HasUncertainty) {
                return;
            }
            var uncertaintyDistribution = createDistribution(
                _distributionType,
                _originalNominalValue,
                _cvUncertainty.Value
            );
            _nominalValue = uncertaintyDistribution.Draw(random);
            _variabilityDistribution = createVariabilityDistribution(_nominalValue);
        }

        private Distribution createVariabilityDistribution(double nominalValue) {
            return HasVariability
                ? createDistribution(_distributionType, nominalValue, _cvVariability.Value)
                : null;
        }

        private static Distribution createDistribution(
            PbkModelParameterDistributionType distributionType,
            double value,
            double cv
        ) {
            return distributionType switch {
                PbkModelParameterDistributionType.LogNormal => LogNormalDistribution.FromMeanAndCv(value, cv),
                PbkModelParameterDistributionType.Normal => NormalDistribution.FromMeanAndCv(value, cv),
                PbkModelParameterDistributionType.LogisticNormal => new LogisticNormalDistribution() {
                    Mu = value,
                    Sigma = cv * value
                },
                _ => throw new NotImplementedException($"Distribution type {distributionType} not supported."),
            };
        }
    }
}
