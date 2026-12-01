using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.KineticConversionCalculation;
using MCRA.Simulation.Calculators.KineticConversionFactorModels;

namespace MCRA.Simulation.Test.Mock.FakeDataGenerators {

    /// <summary>
    /// Class for generating fake kinetic conversion models.
    /// </summary>
    public static class FakeKineticConversionCalculatorGenerator {

        /// <summary>
        /// Creates a dictionary with kinetic model calculators for each substance
        /// </summary>
        public static IDictionary<Compound, IKineticConversionCalculator> CreateAbsorptionFactorKineticModelCalculators(
            ICollection<Compound> substances,
            IDictionary<(ExposureRoute Route, Compound Substance), double> kineticConversionFactors,
            TargetUnit target,
            ExternalExposureUnit externalExposureUnit = ExternalExposureUnit.ugPerKgBWPerDay
        ) {
            var result = substances
                .ToDictionary(
                    r => r,
                    r => CreateAbsorptionFactorKineticModelCalculator(
                        r,
                        [.. kineticConversionFactors
                            .Where(a => a.Key.Substance == r)
                            .Select(c => new KineticConversionFactor() {
                                SubstanceFrom = r,
                                ExposureRouteFrom = c.Key.Route,
                                DoseUnitFrom = ExposureUnitTriple.FromExternalExposureUnit(externalExposureUnit),
                                ConversionFactor = c.Value,
                                SubstanceTo = r,
                                BiologicalMatrixTo = target.BiologicalMatrix,
                                ExpressionTypeTo = target.ExpressionType,
                                DoseUnitTo = target.ExposureUnit
                            })]
                        )
                    );
            return result;
        }

        /// <summary>
        /// Creates a linear kinetic conversion model calculator instance for the specified
        /// substance based on the provided collection of kinetic conversion factors.
        /// </summary>
        public static IKineticConversionCalculator CreateAbsorptionFactorKineticModelCalculator(
            Compound substance,
            ICollection<KineticConversionFactor> kineticConversionFactors
        ) {
            var conversionModels = kineticConversionFactors?
                .Select(c => KineticConversionFactorCalculatorFactory.Create(c, false))
                .ToList();
            return new LinearDoseAggregationCalculator(substance, conversionModels);
        }
    }
}
