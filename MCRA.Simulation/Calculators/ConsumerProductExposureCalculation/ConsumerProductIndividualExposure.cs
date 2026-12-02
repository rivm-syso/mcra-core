using CommandLine;
using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.DietaryExposureCalculation.IndividualDietaryExposureCalculation;
using MCRA.Simulation.Calculators.ExternalExposureCalculation;
using MCRA.Simulation.Objects;

namespace MCRA.Simulation.Calculators.ConsumerProductExposureCalculation {
    public sealed class ConsumerProductIndividualExposure : IExternalIndividualExposure {

        /// <summary>
        /// The original Individual entity.
        /// </summary>
        public SimulatedIndividual SimulatedIndividual { get; set; }

        /// <summary>
        /// Intakes specified per food as eaten.
        /// </summary>
        public List<IIntakePerConsumerProduct> IntakesPerProduct { get; set; }

        /// <summary>
        /// Exposures per route and substance, aggregated over the products, grouped by
        /// exposure path.
        /// </summary>
        public Dictionary<ExposurePath, List<IIntakePerCompound>> ExposuresPerPath {
            get {
                var routes = IntakesPerProduct
                    .SelectMany(r => r.IntakesPerSubstance.Keys)
                    .Distinct();
                var result = routes
                    .ToDictionary(r => new ExposurePath(ExposureSource.ConsumerProducts, r), GetTotalIntakesPerSubstance);
                return result;
            }
        }

        /// <summary>
        /// Gets the total substance exposure summed for the specified route
        /// of the simulated individual.
        /// </summary>
        public double GetExposure(
            ExposureRoute route,
            Compound substance,
            bool isPerPerson
        ) {
            var totalAmount = IntakesPerProduct
                .Where(r => r.IntakesPerSubstance.ContainsKey(route))
                .SelectMany(r => r.IntakesPerSubstance[route])
                .Where(r => r.Compound == substance)
                .Sum(r => r.Amount);
            return isPerPerson ? totalAmount : totalAmount / SimulatedIndividual.BodyWeight;
        }

        /// <summary>
        /// Gets the total substance exposure summed for the specified route and
        /// optionally corrected for the body weight.
        /// </summary>
        public double GetExposure(
            ExposurePath path,
            Compound substance,
            bool isPerPerson
        ) {
            return GetExposure(path.Route, substance, isPerPerson);
        }

        public List<IExternalIndividualDayExposure> ExternalIndividualDayExposures {
            get => throw new NotImplementedException(); set => throw new NotImplementedException();
        }

        /// <summary>
        /// Returns the aggregate exposure per substance of the consumer product individual day exposure.
        /// </summary>
        /// <returns></returns>
        public List<IIntakePerCompound> GetTotalIntakesPerSubstance(ExposureRoute route) {
            var intakesPerSubstance = IntakesPerProduct
                .Where(r => r.IntakesPerSubstance.ContainsKey(route))
                .SelectMany(ipc => ipc.IntakesPerSubstance[route])
                .GroupBy(ipc => ipc.Compound)
                .Select(g => new AggregateIntakePerCompound() {
                    Compound = g.Key,
                    Amount = g.Sum(ipc => ipc.Amount),
                })
                .Cast<IIntakePerCompound>()
                .ToList();
            return intakesPerSubstance;
        }

        /// <summary>
        /// Returns true if this individual day exposure contains one or more positive amounts for the specified
        /// route and substance.
        /// </summary>
        public bool HasPositives(ExposureRoute route, Compound substance) {
            return IntakesPerProduct
                .Any(r => r.IntakesPerSubstance.TryGetValue(route, out var ipcs)
                    && ipcs.Any(ipc => ipc.Compound == substance && ipc.Amount > 0));
        }

        /// <summary>
        /// Calculates the total exposure amount for a specified product, exposure route, and substance, optionally
        /// normalized by body weight.
        /// </summary>
        public double GetExposure(
            ConsumerProduct product,
            ExposureRoute route,
            Compound substance,
            bool isPerPerson
        ) {
            var totalAmount = 0d;
            foreach (var intakePerProduct in IntakesPerProduct) {
                if (intakePerProduct.Product == product
                    && intakePerProduct.IntakesPerSubstance.TryGetValue(route, out var intakes)) {
                    foreach (var intake in intakes) {
                        if (intake.Compound == substance) {
                            totalAmount += intake.Amount;
                        }
                    }
                }
            }

            if (totalAmount == 0d || isPerPerson) {
                return totalAmount;
            }

            return totalAmount / SimulatedIndividual.BodyWeight;
        }
    }
}
