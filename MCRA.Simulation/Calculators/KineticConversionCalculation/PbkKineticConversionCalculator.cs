using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.ExternalExposureCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using MCRA.Simulation.Calculators.PbkModelCalculation.ReverseDoseCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.TargetExposureFromTimeSeriesCalculation;
using MCRA.Simulation.Calculators.TargetExposuresCalculation;
using MCRA.Simulation.Calculators.TargetExposuresCalculation.AggregateExposures;
using MCRA.Simulation.Calculators.TargetExposuresCalculation.KineticConversionFactorCalculation;
using MCRA.Simulation.Objects;
using MCRA.Utils.ProgressReporting;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.KineticConversionCalculation {
    public class PbkKineticConversionCalculator : IKineticConversionCalculator {

        public KineticConversionModelType ModelType => KineticConversionModelType.PbkModel;

        private readonly IPbkModelCalculator _pbkModelCalculator;

        private readonly PbkSimulationSettings _simulationSettings;

        public IPbkModelInstance ModelInstance => _pbkModelCalculator.PbkModelInstance;

        public Compound Substance => _pbkModelCalculator.PbkModelInstance.InputSubstance;

        public List<Compound> OutputSubstances => _pbkModelCalculator.PbkModelInstance.OutputSubstances;

        public PbkKineticConversionCalculator(
            IPbkModelCalculator pbkModelCalculator
        ) {
            _pbkModelCalculator = pbkModelCalculator;
            _simulationSettings = pbkModelCalculator.SimulationSettings;
        }

        public PbkKineticConversionCalculator(
            IPbkModelInstance pbkModelInstance,
            PbkSimulationSettings simulationSettings,
            Dictionary<ExposureRoute, double> absorptionFactors
        ) {
            _pbkModelCalculator = PbkModelCalculatorFactory
                .Create(pbkModelInstance, simulationSettings, absorptionFactors);
            _simulationSettings = simulationSettings;
        }

        /// <summary>
        /// Computes peak target (internal) substance concentrations.
        /// </summary>
        public (List<AggregateIndividualDayExposure> Exposures, PbkTargetExposureCalculationResult PbkResult) CalculateIndividualDayTargetExposures(
            ICollection<IExternalIndividualDayExposure> individualDayExposures,
            ICollection<ExposureRoute> routes,
            ExposureUnitTriple exposureUnit,
            ICollection<TargetUnit> targetUnits,
            IRandom generator,
            ProgressState progressState,
            bool keepPbkSimulationOutputs
        ) {
            var externalIndividualExposures = individualDayExposures
                .Select(r => (r.SimulatedIndividual, new List<IExternalIndividualDayExposure>() { r }))
                .ToList();

            var timeSeriesExposureCharacterisationCalculator = TimeSeriesExposureCharacterisationCalculatorFactory
                .Create(ExposureType.Acute, _simulationSettings);

            var simulationOutput = _pbkModelCalculator
                .Calculate(
                    externalIndividualExposures,
                    exposureUnit,
                    routes,
                    targetUnits,
                    generator,
                    progressState
                );

            var result = new List<AggregateIndividualDayExposure>();
            var simulationOutputs = keepPbkSimulationOutputs
                ? new List<(int? SimulatedIndividualDayId, PbkSimulationOutput SimulationOutput)>()
                : null;
            for (int i = 0; i < individualDayExposures.Count; i++) {
                var externalIndividualExposure = individualDayExposures.ElementAt(i);
                var targetIndividualExposure = timeSeriesExposureCharacterisationCalculator
                    .ComputeSubstanceTargetExposures(simulationOutput[i]);
                simulationOutputs?.Add((externalIndividualExposure.SimulatedIndividualDayId, simulationOutput[i]));
                var internalIndividualExposure = new AggregateIndividualDayExposure() {
                    SimulatedIndividual = externalIndividualExposure.SimulatedIndividual,
                    SimulatedIndividualDayId = externalIndividualExposure.SimulatedIndividualDayId,
                    Day = externalIndividualExposure.Day,
                    ExternalIndividualDayExposure = externalIndividualExposure,
                    InternalTargetExposures = targetIndividualExposure
                };
                result.Add(internalIndividualExposure);
            }
            return (result, keepPbkSimulationOutputs ? new PbkTargetExposureCalculationResult {
                Substance = Substance,
                PbkModelInstance = ModelInstance,
                PbkSimulationOutputs = simulationOutputs
            } : null);
        }

        /// <summary>
        /// Computes long term target (internal) substance concentrations.
        /// </summary>
        public (List<AggregateIndividualExposure> Exposures, PbkTargetExposureCalculationResult PbkResult) CalculateIndividualTargetExposures(
            ICollection<IExternalIndividualExposure> individualExposures,
            ICollection<ExposureRoute> routes,
            ExposureUnitTriple exposureUnit,
            ICollection<TargetUnit> targetUnits,
            IRandom generator,
            ProgressState progressState,
            bool keepPbkSimulationOutputs
        ) {
            var externalIndividualExposures = individualExposures
                .Select(r => (r.SimulatedIndividual, r.ExternalIndividualDayExposures))
                .ToList();

            // Contains for all individuals the exposure pattern.
            var targetExposures = _pbkModelCalculator.Calculate(
                externalIndividualExposures,
                exposureUnit,
                routes,
                targetUnits,
                generator,
                progressState
            );

            var timeSeriesExposureCharacterisationCalculator = TimeSeriesExposureCharacterisationCalculatorFactory
                .Create(ExposureType.Chronic, _simulationSettings);

            var result = new List<AggregateIndividualExposure>();
            var simulationOutputs = keepPbkSimulationOutputs
                ? new List<(int? SimulatedIndividualDayId, PbkSimulationOutput SimulationOutput)>()
                : null;
            for (int i = 0; i < individualExposures.Count; i++) {
                var externalIndividualExposure = individualExposures.ElementAt(i);
                var targetIndividualExposure = timeSeriesExposureCharacterisationCalculator
                    .ComputeSubstanceTargetExposures(targetExposures[i]);
                simulationOutputs?.Add((null, targetExposures[i]));
                var internalIndividualExposure = new AggregateIndividualExposure() {
                    SimulatedIndividual = externalIndividualExposure.SimulatedIndividual,
                    ExternalIndividualExposure = externalIndividualExposure,
                    InternalTargetExposures = targetIndividualExposure
                };
                result.Add(internalIndividualExposure);
            }
            return (result, keepPbkSimulationOutputs ? new PbkTargetExposureCalculationResult {
                Substance = Substance,
                PbkModelInstance = ModelInstance,
                PbkSimulationOutputs = simulationOutputs
            } : null);
        }

        /// <summary>
        /// Override: computes substance internal exposure for the specified individual
        /// day exposure.
        /// </summary>
        public ISubstanceTargetExposure Forward(
            IExternalIndividualDayExposure externalIndividualDayExposure,
            ExposureRoute route,
            ExposureUnitTriple exposureUnit,
            TargetUnit targetUnit,
            ExposureType exposureType,
            IRandom generator
        ) {
            var individualExposureRoutes = new List<(SimulatedIndividual, List<IExternalIndividualDayExposure>)> {
                (externalIndividualDayExposure.SimulatedIndividual,
                new List<IExternalIndividualDayExposure> { externalIndividualDayExposure })
            };
            var targetExposures = _pbkModelCalculator.Calculate(
                individualExposureRoutes,
                exposureUnit,
                [route],
                [targetUnit],
                generator
            );
            var timeSeriesExposureCharacterisationCalculator = TimeSeriesExposureCharacterisationCalculatorFactory
                .Create(exposureType, _simulationSettings);

            var targetIndividualExposure = timeSeriesExposureCharacterisationCalculator
                .ComputeSubstanceTargetExposures(targetExposures.First());
            return targetIndividualExposure[targetUnit.Target].Values.First();
        }

        /// <summary>
        /// Chronic
        /// Calculates an average absorption factor for all routes (forcings) in the kinetic model weighted
        /// by individual sampling weights. For each compound, the external and internal mean exposure is
        /// calculated. The ratio: internal/external is the absorption factor. For the external exposure the
        /// contribution of each route is known, however for the internal exposure the contribution of each
        /// route can not be calculated. The internal exposure is the result of what happens in the kinetic
        /// model and it is no longer possible to backtrack  the contributions of the different routes to the
        /// internal exposure. For a kinetic model containing multiple routes, the absorption factor is the
        /// combined result of all routes. So all routes available in the kinetic model (forcings) are assigned
        /// the same absorption factor (which reflects the the combined result of all routes in the kinetic
        /// model).
        /// </summary>
        public List<KineticConversionFactorResultRecord> ComputeKineticConversionFactors(
            ICollection<IExternalIndividualExposure> externalIndividualExposures,
            ICollection<ExposureRoute> routes,
            ExposureUnitTriple exposureUnit,
            TargetUnit targetUnit,
            IRandom generator
        ) {
            var exposurePerRoutes = computeAverageSubstanceExposurePerRoute(
                externalIndividualExposures,
                Substance,
                routes,
                exposureUnit
            );
            // TODO: not the right place to compute average
            // exposures per route and define nominal individual.
            var individual = new Individual(0) {
                BodyWeight = externalIndividualExposures.Average(c => c.SimulatedIndividual.BodyWeight),
            };
            individual.SetPropertyValue(
                property: new() {
                    PropertyType = IndividualPropertyType.Numeric,
                    Name = "Age"
                },
                doubleValue: externalIndividualExposures.Average(c => c.SimulatedIndividual.Age)
            );

            return computeAbsorptionFactors(
                Substance,
                new(individual, 0),
                routes,
                exposurePerRoutes,
                ExposureType.Chronic,
                exposureUnit,
                targetUnit,
                generator
            );
        }

        /// <summary>
        /// Acute
        /// Calculate absorptionfactors
        /// </summary>
        public List<KineticConversionFactorResultRecord> ComputeKineticConversionFactors(
            ICollection<IExternalIndividualDayExposure> externalIndividualDayExposures,
            ICollection<ExposureRoute> routes,
            ExposureUnitTriple exposureUnit,
            TargetUnit targetUnit,
            IRandom generator
        ) {
            var exposurePerRoutes = computeAverageSubstanceExposurePerRoute(
                externalIndividualDayExposures,
                Substance,
                exposureUnit,
                routes
            );
            // TODO: not the right place to compute average
            // exposures per route and define nominal individual.
            var individual = new SimulatedIndividual(
                new(0) {
                    BodyWeight = externalIndividualDayExposures.Average(c => c.SimulatedIndividual.BodyWeight),
                }, 0);

            return computeAbsorptionFactors(
                Substance,
                individual,
                routes,
                exposurePerRoutes,
                ExposureType.Acute,
                exposureUnit,
                targetUnit,
                generator
            );
        }

        public double Forward(
            SimulatedIndividual individual,
            double dose,
            ExposureRoute route,
            ExposureUnitTriple exposureUnit,
            TargetUnit internalTargetUnit,
            ExposureType exposureType,
            IRandom generator
        ) {
            var externalExposure = ExternalIndividualDayExposure
                .FromSingleDose(
                    route,
                    Substance,
                    dose,
                    exposureUnit,
                    individual
                );
            var internalExposure = Forward(
                externalExposure,
                route,
                exposureUnit,
                internalTargetUnit,
                exposureType,
                generator
            );
            var targetDose = internalExposure.Exposure;
            return targetDose;
        }

        /// <summary>
        /// Override: find the external dose corresponding to the specified internal dose.
        /// </summary>
        public double Reverse(
            SimulatedIndividual individual,
            double dose,
            TargetUnit internalDoseUnit,
            ExposureRoute externalExposureRoute,
            ExposureUnitTriple externalExposureUnit,
            ExposureType exposureType,
            IRandom generator
        ) {
            var reverseDoseCalculator = new ReverseDoseCalculator() {
                Precision = _simulationSettings.PrecisionReverseDoseCalculation,
            };
            return reverseDoseCalculator.Reverse(
                _pbkModelCalculator,
                individual,
                dose,
                internalDoseUnit,
                externalExposureRoute,
                externalExposureUnit,
                exposureType,
                generator
            );
        }

        private List<KineticConversionFactorResultRecord> computeAbsorptionFactors(
            Compound substance,
            SimulatedIndividual individual,
            ICollection<ExposureRoute> routes,
            IDictionary<ExposureRoute, double> exposurePerRoutes,
            ExposureType exposureType,
            ExposureUnitTriple exposureUnit,
            TargetUnit targetUnit,
            IRandom generator
        ) {
            var result = new List<KineticConversionFactorResultRecord>();
            foreach (var route in routes) {
                double factor = double.NaN;
                if (exposurePerRoutes.TryGetValue(route, out var externalDose)) {
                    var internalDose = Forward(
                        individual,
                        externalDose,
                        route,
                        exposureUnit,
                        targetUnit,
                        exposureType,
                        generator
                    );
                    factor = internalDose / externalDose;
                }
                result.Add(new KineticConversionFactorResultRecord() {
                    ExposureRoute = route,
                    Substance = substance,
                    ExternalExposureUnit = exposureUnit,
                    TargetUnit = targetUnit,
                    Factor = factor
                });
            }
            return result;
        }

        /// <summary>
        /// Computes the average of the positive, chronic, substance exposures per route.
        /// NOTE: uses samplingweights to account for weighing of individuals.
        /// </summary>
        private static IDictionary<ExposureRoute, double> computeAverageSubstanceExposurePerRoute(
            ICollection<IExternalIndividualExposure> externalIndividualExposures,
            Compound substance,
            ICollection<ExposureRoute> routes,
            ExposureUnitTriple exposureUnit
        ) {
            var exposurePerRoute = new Dictionary<ExposureRoute, double>();
            foreach (var route in routes) {
                var positives = externalIndividualExposures
                    .Where(e => e.HasPositives(route, substance))
                    .ToList();

                if (positives.Any()) {
                    var averageBodyWeight = positives.Average(c => c.SimulatedIndividual.BodyWeight);
                    var sumOfSamplingWeights = externalIndividualExposures.Sum(c => c.SimulatedIndividual.SamplingWeight);
                    var exposures = positives
                       .Select(r => r.GetExposure(route, substance, isPerPerson: true) * r.SimulatedIndividual.SamplingWeight)
                       .ToList();
                    var exposure = exposures.Sum() / sumOfSamplingWeights;
                    if (exposureUnit.IsPerBodyWeight) {
                        exposure = exposure / averageBodyWeight;
                    }
                    exposurePerRoute.Add(route, exposure);
                }
            }
            return exposurePerRoute;
        }

        /// <summary>
        /// Computes the average of the positive, acute, substance exposures per route.
        /// NOTE: uses samplingweights to account for weighing of individuals.
        /// </summary>
        private static Dictionary<ExposureRoute, double> computeAverageSubstanceExposurePerRoute(
            ICollection<IExternalIndividualDayExposure> externalIndividualDayExposures,
            Compound substance,
            ExposureUnitTriple exposureUnit,
            ICollection<ExposureRoute> routes
        ) {
            var exposurePerRoute = new Dictionary<ExposureRoute, double>();
            foreach (var route in routes) {
                var positives = externalIndividualDayExposures.Where(e => e.HasPositives(route, substance)).ToList();
                if (positives.Any()) {
                    var averageBodyWeight = positives.Average(c => c.SimulatedIndividual.BodyWeight);
                    var sumOfWeights = positives.Sum(c => c.SimulatedIndividual.SamplingWeight);
                    var exposures = positives
                       .Select(r => r.GetExposure(route, substance))
                       .ToList();
                    var exposure = exposures.Sum() / sumOfWeights;
                    if (exposureUnit.IsPerBodyWeight) {
                        exposure = exposure / averageBodyWeight;
                    }
                    exposurePerRoute.Add(route, exposure);
                }
            }
            return exposurePerRoute;
        }
    }
}
