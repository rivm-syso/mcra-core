using MCRA.Simulation.Calculators.PbkModelCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using static MCRA.General.TargetUnit;

namespace MCRA.Simulation.OutputGeneration {
    public abstract class PbkSimulationSectionBase : SummarySection {
        public bool IsLifetime { get; set; }
        public int NumberOfDaysSkipped { get; set; }

        protected static List<T> createSimulationRecords<T>(
            IPbkModelInstance modelInstance,
            IEnumerable<PbkSimulationOutput> outputs
        ) where T : PbkSimulationOutputRecord, new() {
            var parameterDefinitions = modelInstance.KineticModelDefinition
                .GetParameters()
                .ToDictionary(r => r.Id, StringComparer.OrdinalIgnoreCase);
            var instanceParams = modelInstance.DrawParameters(false, null);
            var records = new List<T>();
            foreach (var output in outputs) {
                var parameters = output.ModelParameterValues
                    .Select(r => {
                        if (parameterDefinitions.TryGetValue(r.Key, out var paramDef)
                            && instanceParams.TryGetValue(r.Key, out var instanceParam)
                            && instanceParam != r.Value
                        ) {
                            return new PbkSimulationDrilldownParameterRecord {
                                ParameterCode = r.Key,
                                ParameterDescription = paramDef.Description,
                                Value = r.Value,
                                Unit = paramDef.Unit
                            };
                        }
                        return null;
                    })
                    .Where(r => r != null)
                    .ToList();
                var timeSeries = output.SubstanceTargetLevelTimeSeries
                    .Select(item => new PbkEndpointTimeSeriesRecord {
                        EndpointCode = $"{item.Substance.Code}_{item.TargetUnit.Target}",
                        EndpointName = $"{item.Substance.Name} in {item.TargetUnit.Target.GetDisplayName()}",
                        EndpointUnit = item.TargetUnit.GetShortDisplayName(DisplayOption.UnitOnly),
                        OutputTimeSeries = item.Exposures?.Select(r => (r.Time, r.Exposure)).ToList() ?? [],
                    })
                    .ToList();
                if (output.BodyWeightTimeSeries != null) {
                    timeSeries.Add(new PbkEndpointTimeSeriesRecord {
                        EndpointCode = "BW",
                        EndpointName = "Bodyweight",
                        EndpointUnit = "kg",
                        OutputTimeSeries = [.. output.BodyWeightTimeSeries]
                    });
                }
                records.Add(new T {
                    SimulationId = $"{records.Count + 1}",
                    EndpointTimeSeries = timeSeries,
                    Parameters = parameters
                });
            }
            return records;
        }
    }
}
