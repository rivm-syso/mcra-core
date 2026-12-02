using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.ConsumerProductExposureCalculation;

namespace MCRA.Simulation.OutputGeneration {
    public sealed class ConsumerProductExposuresContributionSection : ConsumerProductExposuresSectionBase {
        public void Summarize(
            ICollection<ConsumerProduct> allConsumerProducts,
            ICollection<ConsumerProductIndividualExposure> consumerProductIndividualExposures,
            IDictionary<Compound, double> relativePotencyFactors,
            IDictionary<Compound, double> membershipProbabilities,
            ICollection<Compound> substances,
            ICollection<ExposureRoute> routes,
            ExposureType exposureType,
            double uncertaintyLowerBound,
            double uncertaintyUpperBound,
            bool isPerPerson
         ) {
            relativePotencyFactors = relativePotencyFactors ?? substances.ToDictionary(r => r, r => 1D);
            membershipProbabilities = membershipProbabilities ?? substances.ToDictionary(r => r, r => 1D);
            if (exposureType == ExposureType.Chronic) {
                SummarizeChronic(
                    allConsumerProducts,
                    consumerProductIndividualExposures,
                    substances,
                    relativePotencyFactors,
                    membershipProbabilities,
                    routes,
                    uncertaintyLowerBound,
                    uncertaintyUpperBound,
                    isPerPerson
                );
            }
        }

        public void SummarizeUncertainty(
            ICollection<ConsumerProduct> allConsumerProducts,
            ICollection<ConsumerProductIndividualExposure> consumerProductIndividualExposures,
            IDictionary<Compound, double> relativePotencyFactors,
            IDictionary<Compound, double> membershipProbabilities,
            ICollection<Compound> substances,
            ICollection<ExposureRoute> routes,
            ExposureType exposureType,
            double uncertaintyLowerBound,
            double uncertaintyUpperBound,
            bool isPerPerson
        ) {
            relativePotencyFactors = relativePotencyFactors ?? substances.ToDictionary(r => r, r => 1D);
            membershipProbabilities = membershipProbabilities ?? substances.ToDictionary(r => r, r => 1D);
            if (exposureType == ExposureType.Chronic) {
                SummarizeChronicUncertainty(
                    allConsumerProducts,
                    consumerProductIndividualExposures,
                    substances,
                    relativePotencyFactors,
                    membershipProbabilities,
                    routes,
                    isPerPerson
                );
            }
        }
    }
}
