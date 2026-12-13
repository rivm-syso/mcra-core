using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.PbkModelCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using MCRA.Simulation.Calculators.TargetExposuresCalculation;
using MCRA.Simulation.Calculators.TargetExposuresCalculation.AggregateExposures;
using MCRA.Utils.ExtensionMethods;

namespace MCRA.Simulation.OutputGeneration {
    public class PbkModelTimeCourseSection : PbkSimulationSectionBase {

        public string SubstanceCode { get; set; }
        public string SubstanceName { get; set; }
        public bool IsRankedByTargetExposure { get; set; }
        public int TotalCandidateCount { get; set; }
        public int SelectionLimit { get; set; }
        public ExposureType ExposureType { get; set; }

        public List<PbkModelTimeCourseDrilldownRecord> TimeCourseDrilldownRecords { get; set; }

        public void Summarize<T>(
            IPbkModelInstance pbkModelInstance,
            ICollection<T> targetExposures,
            ICollection<ExposureRoute> routes,
            Compound substance,
            ICollection<TargetUnit> targetUnits,
            ExposureUnitTriple externalExposureUnit,
            bool isLifetime,
            int nonStationaryPeriod,
            ICollection<Compound> outputSubstances = null,
            PbkTargetExposureCalculationResult pbkResult = null,
            bool isRankedByTargetExposure = false,
            int totalCandidateCount = 0,
            int selectionLimit = 0,
            ExposureType exposureType = default
        ) where T : AggregateIndividualExposureBase {
            if (targetUnits.Count > 1) {
                throw new NotImplementedException();
            }

            var targetUnit = targetUnits.FirstOrDefault();
            SubstanceCode = substance.Code;
            SubstanceName = substance.Name;
            IsRankedByTargetExposure = isRankedByTargetExposure;
            TotalCandidateCount = totalCandidateCount;
            SelectionLimit = selectionLimit;
            ExposureType = exposureType;

            var selectedSubstances = outputSubstances?.ToHashSet() ?? [substance];
            var selectedExposures = targetExposures.ToList();
            var outputs = pbkResult?.PbkSimulationOutputs?.ToDictionary(
                r => (r.SimulationOutput.SimulatedIndividual.Id, r.SimulatedIndividualDayId),
                r => r.SimulationOutput
            );
            var details = outputs?.Count > 0 && selectedExposures.Count > 0
                ? createSimulationRecords<PbkSimulationOutputRecord>(
                    pbkResult.PbkModelInstance,
                    selectedExposures.Select(r => {
                        var dayId = r is AggregateIndividualDayExposure day ? (int?)day.SimulatedIndividualDayId : null;
                        return outputs[(r.SimulatedIndividual.Id, dayId)];
                    })
                )
                : null;
            TimeCourseDrilldownRecords = selectedExposures.Select((exposure, index) => {
                var record = getDrillDownSubstanceExposure(
                    exposure, substance, routes, targetUnit, externalExposureUnit, selectedSubstances, index + 1
                );
                if (details != null) {
                    record.Parameters = details[index].Parameters;
                    foreach (var endpoint in details[index].EndpointTimeSeries) {
                        if (!record.EndpointTimeSeries.Any(r => r.EndpointCode == endpoint.EndpointCode)) {
                            record.EndpointTimeSeries.Add(endpoint);
                        }
                    }
                }
                return record;
            }).ToList();
            IsLifetime = isLifetime;
            NumberOfDaysSkipped = nonStationaryPeriod;
        }

        private PbkModelTimeCourseDrilldownRecord getDrillDownSubstanceExposure(
            AggregateIndividualExposureBase aggregateExposure,
            Compound substance,
            ICollection<ExposureRoute> routes,
            TargetUnit targetUnit,
            ExposureUnitTriple externalExposureUnit,
            ISet<Compound> outputSubstances,
            int simulationId
        ) {
            var individual = aggregateExposure.SimulatedIndividual;
            var dayId = aggregateExposure is AggregateIndividualDayExposure day ? day.Day : null;
            var record = new PbkModelTimeCourseDrilldownRecord {
                SimulationId = simulationId.ToString(),
                IndividualCode = individual.Code,
                Day = dayId,
                BodyWeight = individual.BodyWeight,
                Age = individual.Age ?? double.NaN,
                ExternalExposure = aggregateExposure.GetTotalExternalExposureForSubstance(substance, externalExposureUnit.IsPerUnit),
                Unit = targetUnit.GetShortDisplayName(),
                BiologicalMatrix = targetUnit.BiologicalMatrix != BiologicalMatrix.Undefined
                    ? targetUnit.BiologicalMatrix.GetDisplayName() : null,
                ExpressionType = targetUnit.ExpressionType != ExpressionType.None
                    ? targetUnit.ExpressionType.GetDisplayName() : null
            };
            var exposurePerRoute = routes.ToDictionary(
                route => route,
                route => aggregateExposure.GetTotalRouteExposureForSubstance(route, substance, externalExposureUnit.IsPerUnit)
            );
            record.Oral = exposurePerRoute.TryGetValue(ExposureRoute.Oral, out var oral) ? oral : null;
            record.Dermal = exposurePerRoute.TryGetValue(ExposureRoute.Dermal, out var dermal) ? dermal : null;
            record.Inhalation = exposurePerRoute.TryGetValue(ExposureRoute.Inhalation, out var inhalation) ? inhalation : null;
            record.InputExposures = exposurePerRoute.Select(r => new PbkSimulationInputExposureRecord {
                ExposureRoute = r.Key.GetDisplayName(),
                Exposure = r.Value,
                Unit = externalExposureUnit.GetShortDisplayName()
            }).ToList();

            if (aggregateExposure.InternalTargetExposures.TryGetValue(targetUnit.Target, out var exposures)) {
                foreach (var pattern in exposures.Where(r => outputSubstances.Contains(r.Key))
                    .Select(r => r.Value).OfType<SubstanceTargetExposurePattern>()) {
                    if (pattern.Substance == substance) {
                        record.TargetExposure = pattern.Exposure;
                        record.RelativeCompartmentWeight = pattern.RelativeCompartmentWeight;
                        record.RatioInternalExternal = pattern.Exposure / record.ExternalExposure;
                    }
                    record.EndpointTimeSeries.Add(new PbkEndpointTimeSeriesRecord {
                        EndpointCode = $"{pattern.Substance.Code}_{pattern.Target}",
                        EndpointName = $"{pattern.Substance.Name} in {pattern.Target.GetDisplayName()}",
                        EndpointUnit = pattern.TimeSeries.TargetUnit.GetShortDisplayName(TargetUnit.DisplayOption.UnitOnly),
                        OutputTimeSeries = pattern.TargetExposuresPerTimeUnit?.Select(r => (r.Time, r.Exposure)).ToList() ?? [],
                        ReferenceValue = pattern.Exposure
                    });
                }
            }
            return record;
        }
    }
}
