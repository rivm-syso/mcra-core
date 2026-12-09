using DocumentFormat.OpenXml.Spreadsheet;
using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.KineticConversionFactorModels.KineticConversionFactorModelCalculation;
using static MCRA.General.TargetUnit;

namespace MCRA.Simulation.OutputGeneration {

    public class PbkSimulationDrilldownSection : SummarySection {

        public bool IsLifetime { get; set; }
        public int NumberOfDaysSkipped { get; set; }
        public string DoseUnit { get; set; }

        public List<PbkSimulationDrilldownRecord> Records { get; set; }

        public void Summarize(
            KineticConversionFactorCalculationResult resultRecord,
            ExposureUnitTriple exposureUnit,
            bool isLifeTime,
            int numberOfDaysSkipped,
            int limit
        ) {
            var ix = 0;
            var drilldownRecords = new List<PbkSimulationDrilldownRecord>();
            var selectedDrilldownRecords = resultRecord.PbkSimulationOutputs
                .OrderByDescending(r => r.Dose)
                .Take(limit)
                .ToList();
            var parameterDefinitions = resultRecord.PbkModelInstance.KineticModelDefinition
                .GetParameters()
                .ToDictionary(r => r.Id, StringComparer.OrdinalIgnoreCase);
            var instanceParams = resultRecord.PbkModelInstance.DrawParameters(false, null);
            foreach (var output in selectedDrilldownRecords) {
                ix++;
                var parameters = output.SimulationOutput.ModelParameterValues
                    .Select(r => {
                        if (parameterDefinitions.TryGetValue(r.Key, out var paramDef)
                            && instanceParams.TryGetValue(r.Key, out var instanceParam)
                            && instanceParam != r.Value
                        ) {
                            return new PbkSimulationDrilldownParameterRecord() {
                                ParameterCode = r.Key,
                                ParameterDescription = paramDef?.Description,
                                Value = r.Value,
                                Unit = paramDef?.Unit
                            };
                        }
                        return null;
                    })
                    .Where(r => r != null)
                    .ToList();
                var records = new List<PbkEndpointTimeSeriesRecord>();
                foreach (var item in output.SimulationOutput.SubstanceTargetLevelTimeSeries) {
                    var record = new PbkEndpointTimeSeriesRecord() {
                        EndpointCode = $"{item.Substance.Code}_{item.TargetUnit.Target}",
                        EndpointName = $"{item.Substance.Name} in {item.TargetUnit.Target.GetDisplayName()}",
                        EndpointUnit = item.TargetUnit.GetShortDisplayName(DisplayOption.UnitOnly),
                        OutputTimeSeries = [.. item.Exposures.Select(r => (r.Time, r.Exposure))],
                    };
                    records.Add(record);
                }
                if (output.SimulationOutput.BodyWeightTimeSeries != null) {
                    var record = new PbkEndpointTimeSeriesRecord() {
                        EndpointCode = $"BW",
                        EndpointName = $"Bodyweight",
                        EndpointUnit = "kg",
                        OutputTimeSeries = [.. output.SimulationOutput.BodyWeightTimeSeries]
                    };
                    records.Add(record);
                }
                var drilldownRecord = new PbkSimulationDrilldownRecord() {
                    SimulationId = $"{ix}",
                    Dose = output.Dose,
                    DoseRoute = resultRecord.Route,
                    SubstanceCode = resultRecord.Substance.Code,
                    SubstanceName = resultRecord.Substance.Name,
                    EndpointTimeSeries = records,
                    Parameters = parameters
                };
                drilldownRecords.Add(drilldownRecord);
            }
            Records = drilldownRecords;
            NumberOfDaysSkipped = numberOfDaysSkipped;
            IsLifetime = isLifeTime;
            DoseUnit = exposureUnit.GetShortDisplayName();
        }
    }
}
