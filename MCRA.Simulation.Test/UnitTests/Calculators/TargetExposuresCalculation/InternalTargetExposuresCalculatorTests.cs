using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.ExternalExposureCalculation;
using MCRA.Simulation.Calculators.KineticConversionCalculation;
using MCRA.Simulation.Calculators.KineticConversionFactorModels;
using MCRA.Simulation.Calculators.PbkModelCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using MCRA.Simulation.Calculators.TargetExposuresCalculation;
using MCRA.Simulation.Calculators.TargetExposuresCalculation.AggregateExposures;
using MCRA.Simulation.Objects;
using MCRA.Simulation.Test.Mock.FakeDataGenerators;
using MCRA.Utils.ProgressReporting;
using MCRA.Utils.Statistics;
using Moq;

namespace MCRA.Simulation.Test.UnitTests.Calculators.TargetExposuresCalculation {
    [TestClass]
    public class InternalTargetExposuresCalculatorTests {
        [TestMethod]
        public void InternalTargetExposuresCalculator_AcuteOutputsAreGroupedByInputSubstanceAndIndividualDay() {
            var first = new Compound { Code = "first" };
            var second = new Compound { Code = "second" };
            var metabolite = new Compound { Code = "metabolite" };
            var target = TargetUnit.FromInternalDoseUnit(DoseUnit.ugPerL, BiologicalMatrix.Liver);
            var individual = new SimulatedIndividual(new Individual(0), 42);
            var days = new List<IExternalIndividualDayExposure> {
                new ExternalIndividualDayExposure([]) { SimulatedIndividual = individual, SimulatedIndividualDayId = 10 },
                new ExternalIndividualDayExposure([]) { SimulatedIndividual = individual, SimulatedIndividualDayId = 11 }
            };
            var firstCalculator = createPbkCalculator(first, metabolite, target, 2);
            var secondCalculator = createPbkCalculator(second, second, target, 3);
            var calculator = new InternalTargetExposuresCalculator(
                new KineticConversionCalculatorProvider(new Dictionary<Compound, IKineticConversionCalculator> {
                    [first] = firstCalculator,
                    [second] = secondCalculator
                })
            );

            var calculation = calculator.ComputeAcute(
                days, [first, second], [ExposureRoute.Oral],
                ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.mgPerKgBWPerDay),
                [target], new McraRandomGenerator(1), new CompositeProgressState(), true
            );
            var retained = calculation.PbkCalculationResults;

            Assert.HasCount(2, retained);
            Assert.AreSame(first, retained[0].Substance);
            Assert.AreSame(firstCalculator.ModelInstance, retained[0].PbkModelInstance);
            Assert.AreSame(second, retained[1].Substance);
            foreach (var result in retained) {
                Assert.HasCount(2, result.PbkSimulationOutputs);
                var outputs = result.PbkSimulationOutputs.ToDictionary(r => r.SimulatedIndividualDayId.Value, r => r.SimulationOutput);
                Assert.AreSame(individual, outputs[10].SimulatedIndividual);
                Assert.AreSame(individual, outputs[11].SimulatedIndividual);
                Assert.AreEqual(123d, outputs[10].ModelParameterValues["parameter"]);
                Assert.AreEqual(124d, outputs[11].ModelParameterValues["parameter"]);
            }
            var firstOutputs = retained[0].PbkSimulationOutputs.ToDictionary(r => r.SimulatedIndividualDayId.Value, r => r.SimulationOutput);
            Assert.AreSame(metabolite, firstOutputs[10].SubstanceTargetLevelTimeSeries[0].Substance);
            Assert.AreEqual(2d, firstOutputs[10].SubstanceTargetLevelTimeSeries[0].Exposures[0].Exposure);
            Assert.AreEqual(3d, firstOutputs[11].SubstanceTargetLevelTimeSeries[0].Exposures[0].Exposure);
            var exposuresByDay = calculation.Exposures.ToDictionary(r => r.SimulatedIndividualDayId);
            Assert.AreEqual(2d, exposuresByDay[10].GetSubstanceExposure(target.Target, metabolite));
            Assert.AreEqual(3d, exposuresByDay[11].GetSubstanceExposure(target.Target, metabolite));
            Assert.AreEqual(3d, exposuresByDay[10].GetSubstanceExposure(target.Target, second));
            Assert.AreEqual(4d, exposuresByDay[11].GetSubstanceExposure(target.Target, second));
        }

        [TestMethod]
        public void InternalTargetExposuresCalculator_ChronicOutputsRetainIndividualWithoutIndividualDay() {
            var substance = new Compound { Code = "first" };
            var target = TargetUnit.FromInternalDoseUnit(DoseUnit.ugPerL, BiologicalMatrix.Liver);
            var individual = new SimulatedIndividual(new Individual(0), 42);
            var day = new ExternalIndividualDayExposure([]) { SimulatedIndividual = individual, SimulatedIndividualDayId = 10 };
            var external = ExternalIndividualExposure.FromIndividualDayExposure(day);
            var pbkCalculator = createPbkCalculator(substance, substance, target, 4);
            var calculator = new InternalTargetExposuresCalculator(
                new KineticConversionCalculatorProvider(new Dictionary<Compound, IKineticConversionCalculator> {
                    [substance] = pbkCalculator
                })
            );

            var calculation = calculator.ComputeChronic(
                [external], [substance], [ExposureRoute.Oral],
                ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.mgPerKgBWPerDay),
                [target], new McraRandomGenerator(1), new CompositeProgressState(), true
            );

            Assert.HasCount(1, calculation.PbkCalculationResults);
            var retained = calculation.PbkCalculationResults.Single();
            Assert.HasCount(1, retained.PbkSimulationOutputs);
            var output = retained.PbkSimulationOutputs[0];
            Assert.IsNull(output.SimulatedIndividualDayId);
            Assert.AreSame(individual, output.SimulationOutput.SimulatedIndividual);
            Assert.AreEqual(123d, output.SimulationOutput.ModelParameterValues["parameter"]);
            Assert.AreEqual(4d, calculation.Exposures.Single().GetSubstanceExposure(target.Target, substance));
        }

        [TestMethod]
        public void InternalTargetExposuresCalculator_NonPbkCalculationsDoNotProducePbkResults() {
            var substance = new Compound { Code = "linear" };
            var individual = new SimulatedIndividual(new Individual(0) { BodyWeight = 70 }, 42);
            var target = TargetUnit.FromInternalDoseUnit(DoseUnit.ugPerL, BiologicalMatrix.Liver);
            var unit = ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.ugPerKgBWPerDay);
            var day = ExternalIndividualDayExposure.FromSingleDose(ExposureRoute.Oral, substance, 10, unit, individual);
            day.SimulatedIndividualDayId = 10;
            var factors = FakeKineticConversionFactorModelsGenerator.CreateKineticConversionFactors(
                [substance], [ExposureRoute.Oral], target
            );
            var models = factors.Select(r => KineticConversionFactorCalculatorFactory.Create(r, false)).ToList();
            var linear = new LinearDoseAggregationCalculator(substance, models);
            var calculator = new InternalTargetExposuresCalculator(
                new KineticConversionCalculatorProvider(new Dictionary<Compound, IKineticConversionCalculator> {
                    [substance] = linear
                })
            );

            var calculation = calculator.ComputeAcute(
                [day], [substance], [ExposureRoute.Oral], unit, [target],
                new McraRandomGenerator(1), new CompositeProgressState(), true
            );

            Assert.IsEmpty(calculation.PbkCalculationResults);
            var exposure = calculation.Exposures.Single();
            Assert.AreEqual(10, exposure.SimulatedIndividualDayId);
            Assert.AreEqual(5d, exposure.GetSubstanceExposure(target.Target, substance), 1e-10);
        }

        [TestMethod]
        public void InternalTargetExposuresCalculator_RetentionIsOptionalAndLaterCalculationsDoNotChangeRetainedOutputs() {
            var substance = new Compound { Code = "first" };
            var target = TargetUnit.FromInternalDoseUnit(DoseUnit.ugPerL, BiologicalMatrix.Liver);
            var individual = new SimulatedIndividual(new Individual(0), 42);
            var day = new ExternalIndividualDayExposure([]) { SimulatedIndividual = individual, SimulatedIndividualDayId = 10 };
            var laterDay = new ExternalIndividualDayExposure([]) { SimulatedIndividual = individual, SimulatedIndividualDayId = 11 };
            var pbkCalculator = createPbkCalculator(substance, substance, target, 4);
            var provider = new KineticConversionCalculatorProvider(new Dictionary<Compound, IKineticConversionCalculator> {
                [substance] = pbkCalculator
            });
            var calculator = new InternalTargetExposuresCalculator(provider);
            var unit = ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.mgPerKgBWPerDay);

            var first = calculator.ComputeAcute(
                [day], [substance], [ExposureRoute.Oral], unit, [target], new McraRandomGenerator(1), new CompositeProgressState(), true
            );
            var originalOutput = first.PbkCalculationResults.Single().PbkSimulationOutputs.Single().SimulationOutput;
            var second = calculator.ComputeAcute(
                [day], [substance], [ExposureRoute.Oral], unit, [target], new McraRandomGenerator(1), new CompositeProgressState(), false
            );
            var third = calculator.ComputeAcute(
                [laterDay], [substance], [ExposureRoute.Oral], unit, [target], new McraRandomGenerator(1), new CompositeProgressState(), true
            );

            Assert.IsNull(second.PbkCalculationResults);
            Assert.HasCount(1, first.PbkCalculationResults.Single().PbkSimulationOutputs);
            Assert.AreSame(originalOutput, first.PbkCalculationResults.Single().PbkSimulationOutputs.Single().SimulationOutput);
            Assert.AreEqual(123d, originalOutput.ModelParameterValues["parameter"]);
            Assert.AreEqual(4d, originalOutput.SubstanceTargetLevelTimeSeries.Single().Exposures[0].Exposure);
            var laterOutput = third.PbkCalculationResults.Single().PbkSimulationOutputs.Single().SimulationOutput;
            Assert.AreNotSame(originalOutput, laterOutput);
            Assert.AreEqual(124d, laterOutput.ModelParameterValues["parameter"]);
            Assert.AreEqual(5d, laterOutput.SubstanceTargetLevelTimeSeries.Single().Exposures[0].Exposure);
            Assert.AreEqual(4d, first.Exposures.Single().GetSubstanceExposure(target.Target, substance));
            Assert.AreEqual(4d, second.Exposures.Single().GetSubstanceExposure(target.Target, substance));
        }

        [TestMethod]
        public void InternalTargetExposuresCalculator_UnsupportedConversionCalculatorFailsExplicitly() {
            var substance = new Compound { Code = "unsupported" };
            var individual = new SimulatedIndividual(new Individual(0), 42);
            var day = new ExternalIndividualDayExposure([]) { SimulatedIndividual = individual, SimulatedIndividualDayId = 10 };
            var model = new Mock<IKineticConversionCalculator>();
            var calculator = new InternalTargetExposuresCalculator(
                new KineticConversionCalculatorProvider(new Dictionary<Compound, IKineticConversionCalculator> {
                    [substance] = model.Object
                })
            );

            Assert.Throws<NotSupportedException>(() => calculator.ComputeAcute(
                [day], [substance], [], ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.mgPerKgBWPerDay),
                [], new McraRandomGenerator(1), new CompositeProgressState(), true
            ));
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void InternalTargetExposuresCalculator_ComputeKineticConversionFactors_CollectsResultsPerSubstanceAndRoute(bool chronic) {
            var first = new Compound { Code = "first" };
            var second = new Compound { Code = "second" };
            var substances = new[] { first, second };
            var routes = new[] { ExposureRoute.Oral, ExposureRoute.Dermal };
            var target = TargetUnit.FromInternalDoseUnit(DoseUnit.ugPerL, BiologicalMatrix.Liver);
            var unit = ExposureUnitTriple.FromExternalExposureUnit(ExternalExposureUnit.ugPerKgBWPerDay);
            var factors = FakeKineticConversionFactorModelsGenerator.CreateKineticConversionFactors(substances, routes, target);
            foreach (var factor in factors.Where(r => r.SubstanceFrom == second)) {
                factor.ConversionFactor = 0.25;
            }
            var models = factors.Select(r => KineticConversionFactorCalculatorFactory.Create(r, false)).ToList();
            var calculator = new InternalTargetExposuresCalculator(new KineticConversionCalculatorProvider(
                substances.ToDictionary(r => r, r => (IKineticConversionCalculator)new LinearDoseAggregationCalculator(r, models))
            ));
            var individual = new SimulatedIndividual(new Individual(0) { BodyWeight = 70 }, 42);
            var day = ExternalIndividualDayExposure.FromSingleDose(ExposureRoute.Oral, first, 10, unit, individual);
            var random = new McraRandomGenerator(1);

            var results = chronic
                ? calculator.ComputeKineticConversionFactors(
                    substances, routes,
                    new[] { new AggregateIndividualExposure { ExternalIndividualExposure = ExternalIndividualExposure.FromIndividualDayExposure(day) } },
                    unit, target, random
                )
                : calculator.ComputeKineticConversionFactors(
                    substances, routes,
                    new[] { new AggregateIndividualDayExposure { ExternalIndividualDayExposure = day } },
                    unit, target, random
                );

            Assert.HasCount(4, results);
            var lookup = results.ToDictionary(r => (r.Substance, r.ExposureRoute));
            foreach (var route in routes) {
                Assert.AreEqual(0.5d, lookup[(first, route)].Factor, 1e-10);
                Assert.AreEqual(0.25d, lookup[(second, route)].Factor, 1e-10);
                Assert.AreSame(target, lookup[(first, route)].TargetUnit);
                Assert.AreEqual(unit, lookup[(second, route)].ExternalExposureUnit);
            }
        }

        private static PbkKineticConversionCalculator createPbkCalculator(
            Compound inputSubstance, Compound outputSubstance, TargetUnit target, double concentration
        ) {
            var model = new Mock<IPbkModelInstance>();
            model.SetupGet(r => r.InputSubstance).Returns(inputSubstance);
            var pbk = new Mock<IPbkModelCalculator>();
            pbk.SetupGet(r => r.PbkModelInstance).Returns(model.Object);
            pbk.SetupGet(r => r.SimulationSettings).Returns(new PbkSimulationSettings {
                NonStationaryPeriod = 0,
                PbkSimulationMethod = PbkSimulationMethod.Standard
            });
            pbk.Setup(r => r.Calculate(
                It.IsAny<ICollection<(SimulatedIndividual Individual, List<IExternalIndividualDayExposure> IndividualDayExposures)>>(),
                It.IsAny<ExposureUnitTriple>(), It.IsAny<ICollection<ExposureRoute>>(), It.IsAny<ICollection<TargetUnit>>(),
                It.IsAny<IRandom>(), It.IsAny<ProgressState>()
            )).Returns((ICollection<(SimulatedIndividual Individual, List<IExternalIndividualDayExposure> IndividualDayExposures)> inputs,
                ExposureUnitTriple unit, ICollection<ExposureRoute> routes, ICollection<TargetUnit> targets,
                IRandom random, ProgressState progress) => inputs.Select(input => {
                    var dayId = input.IndividualDayExposures[0].SimulatedIndividualDayId;
                    var value = concentration + dayId - 10;
                    return new PbkSimulationOutput {
                        SimulatedIndividual = input.Individual,
                        ModelParameterValues = new Dictionary<string, double> { ["parameter"] = 113 + dayId },
                        SubstanceTargetLevelTimeSeries = [new SubstanceTargetExposureTimeSeries {
                            Substance = outputSubstance,
                            TargetUnit = target,
                            Exposures = [new SubstanceTargetExposureTimePoint(0, value), new SubstanceTargetExposureTimePoint(1, value)]
                        }]
                    };
                }).ToList());
            return new PbkKineticConversionCalculator(pbk.Object);
        }
    }
}
