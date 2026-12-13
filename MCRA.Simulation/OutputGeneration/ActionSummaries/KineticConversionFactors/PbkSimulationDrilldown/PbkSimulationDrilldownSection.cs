using MCRA.General;
using MCRA.Simulation.Calculators.KineticConversionFactorModels.KineticConversionFactorModelCalculation;

namespace MCRA.Simulation.OutputGeneration {

    public class PbkSimulationDrilldownSection : PbkSimulationSectionBase {

        public string DoseUnit { get; set; }

        public List<PbkSimulationDrilldownRecord> Records { get; set; }

        public void Summarize(
            KineticConversionFactorCalculationResult resultRecord,
            ExposureUnitTriple exposureUnit,
            bool isLifeTime,
            int numberOfDaysSkipped,
            int limit
        ) {
            var selectedOutputs = resultRecord.PbkSimulationOutputs
                .OrderByDescending(r => r.Dose)
                .Take(limit)
                .ToList();
            var records = createSimulationRecords<PbkSimulationDrilldownRecord>(
                resultRecord.PbkModelInstance, selectedOutputs.Select(r => r.SimulationOutput));
            for (var i = 0; i < records.Count; i++) {
                records[i].Dose = selectedOutputs[i].Dose;
                records[i].DoseRoute = resultRecord.Route;
                records[i].SubstanceCode = resultRecord.Substance.Code;
                records[i].SubstanceName = resultRecord.Substance.Name;
            }
            Records = records;
            NumberOfDaysSkipped = numberOfDaysSkipped;
            IsLifetime = isLifeTime;
            DoseUnit = exposureUnit.GetShortDisplayName();
        }
    }
}
