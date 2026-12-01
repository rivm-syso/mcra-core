using MCRA.General;
using MCRA.Simulation.OutputGeneration;
using MCRA.Simulation.OutputGeneration.ActionSummaries.TargetExposures.Generic;
using MCRA.Simulation.Test.Mock.FakeDataGenerators;
using MCRA.Utils.Statistics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MCRA.Simulation.Test.UnitTests.OutputGeneration.ActionSummaries.TargetExposures {
    /// <summary>
    /// OutputGeneration, ActionSummaries, TargetExposures, ExposureByCompound, ByCompound
    /// </summary>
    [TestClass]
    public class ContributionBySubstanceUpperPieChartTests : ChartCreatorTestBase {
        /// <summary>
        /// Summarize chronic aggregate, create chart and test UpperDistributionCompoundSection view
        /// </summary>
        [TestMethod]
        public void ContributionBySubstanceUpperPieChart_TestChronic() {
            var seed = 1;
            var random = new McraRandomGenerator(seed);
            var allRoutes = new[] { ExposureRoute.Dermal, ExposureRoute.Oral, ExposureRoute.Inhalation };
            var targetUnit = TargetUnit.FromInternalDoseUnit(DoseUnit.ugPerL, BiologicalMatrix.Liver);
            for (int numIndividuals = 1; numIndividuals < 100; numIndividuals++) {
                var routes = allRoutes.Where(r => random.NextDouble() > .5).ToList();
                var paths = FakeExposurePathGenerator.Create([.. routes]);
                var individualDays = FakeIndividualDaysGenerator.CreateSimulatedIndividualDays(numIndividuals, 2, false, random);
                var substances = FakeSubstancesGenerator.Create(random.Next(1, 4));
                var rpfs = substances.ToDictionary(r => r, r => 1d);
                var memberships = substances.ToDictionary(r => r, r => 1d);
                var kineticConversionFactors = FakeAbsorptionFactorsGenerator.CreateAbsorptionFactors(substances, .1);
                var kineticModelCalculators = FakeKineticConversionCalculatorGenerator.CreateAbsorptionFactorKineticModelCalculators(
                    substances,
                    kineticConversionFactors,
                    targetUnit
                );
                var externalExposuresUnit = ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.ugPerKgBWPerDay);
                var aggregateIndividualExposures = FakeAggregateIndividualExposuresGenerator.Create(
                    individualDays,
                    substances,
                    paths,
                    kineticModelCalculators,
                    externalExposuresUnit,
                    targetUnit,
                    random
                );

                var section = new ContributionBySubstanceUpperSection();
                section.Summarize(
                    aggregateIndividualExposures,
                    substances,
                    rpfs,
                    memberships,
                    kineticConversionFactors,
                    null,
                    97.5,
                    2.5,
                    97.5,
                    false
                );
                if (aggregateIndividualExposures.Any(r => r.IsPositiveTargetExposure(targetUnit.Target)) && section.NumberOfIntakes > 0) {
                    Assert.AreEqual(100D, section.Records.Sum(c => c.ContributionPercentage), .001);
                }
                var chart = new InternalExposureUpperContributionPieChartCreator<SubstanceContributorKey, ContributionBySubstanceRecord>(section.Records, false, "");
                RenderChart(chart, $"TestCreate1");
                AssertIsValidView(section);
            }
        }
    }
}
