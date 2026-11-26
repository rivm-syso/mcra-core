using MCRA.Simulation.Calculators.EnvironmentalBurdenOfDiseaseCalculation;
using MCRA.Utils.ExtensionMethods;

namespace MCRA.Simulation.OutputGeneration {
    public sealed class EnvironmentalBurdenOfDiseaseSummarySection : ActionSummarySectionBase {
        public List<EnvironmentalBurdenOfDiseaseSummaryRecord> Records { get; set; }
        public bool IsCumulative { get; set; }

        public void Summarize(
            List<EnvironmentalBurdenOfDiseaseResultRecord> environmentalBurdenOfDiseases,
            bool cumulative
        ) {
            IsCumulative = cumulative;
            Records = [.. environmentalBurdenOfDiseases.Select(getEbdSummaryRecord)];
        }

        public void SummarizeUncertainty(
            List<EnvironmentalBurdenOfDiseaseResultRecord> results,
            double lowerBound,
            double upperBound
        ) {
            var resultsSummaryRecords = results
                .Select(getEbdSummaryRecord)
                .Where(c => c != null)
                .ToList();
            var lookup = resultsSummaryRecords
                .ToDictionary(r => (r.PopulationCode, r.BodIndicator, r.SourceIndicators, r.ErfCode));
            foreach (var record in Records) {
                record.UncertaintyLowerBound = lowerBound;
                record.UncertaintyUpperBound = upperBound;
                var resultSummaryRecord = lookup[(record.PopulationCode, record.BodIndicator, record.SourceIndicators, record.ErfCode)];
                record.TotalAttributableBods.Add(
                    resultSummaryRecord.TotalAttributableBod
                );
                record.TotalPopulationAttributableFractions.Add(
                    resultSummaryRecord.TotalPopulationAttributableFraction
                );
                record.TotalPopulationShifts.Add(
                    resultSummaryRecord.TotalPopulationShift
                );
                record.TotalAttributableBodsStandardised.Add(
                   resultSummaryRecord.TotalAttributableBod / resultSummaryRecord.PopulationSize
                );
            }
        }

        private static EnvironmentalBurdenOfDiseaseSummaryRecord getEbdSummaryRecord(
            EnvironmentalBurdenOfDiseaseResultRecord ebdResultRecord
        ) {
            var attributingBinRecords = ebdResultRecord.EnvironmentalBurdenOfDiseaseResultBinRecords
                .Where(bin => bin.AttributableBod > 0);
            var totalAttributableBod = attributingBinRecords
                .Sum(bin => bin.AttributableBod);
            var totalPopulationAttributableFraction = attributingBinRecords
                .Sum(bin => bin.AttributableFraction * bin.ExposurePercentileBin.Percentage) / 100;
            var totalPopulationShift = attributingBinRecords
                .Sum(bin => bin.PercentileSpecificShift * bin.ExposurePercentileBin.Percentage) / 100;
            var population = ebdResultRecord.Population;
            return new EnvironmentalBurdenOfDiseaseSummaryRecord {
                PopulationSize = population?.Size > 0 ? population.Size : double.NaN,
                BodIndicator = ebdResultRecord.BodIndicator.GetShortDisplayName(),
                SourceIndicators = (ebdResultRecord.SourceIndicatorList.Count > 0)
                    ? string.Join(" -> ", ebdResultRecord.SourceIndicatorList)
                    : string.Empty,
                PopulationCode = ebdResultRecord.Population?.Code,
                PopulationName = ebdResultRecord.Population?.Name,
                SubstanceCode = ebdResultRecord.Substance.Code,
                SubstanceName = ebdResultRecord.Substance.Name,
                EffectCode = ebdResultRecord.Effect.Code,
                EffectName = ebdResultRecord.Effect.Name,
                ErfCode = ebdResultRecord.ExposureResponseModel.Code,
                ErfName = ebdResultRecord.ExposureResponseModel.Name,
                TotalAttributableBod = totalAttributableBod,
                TotalAttributableBods = [],
                TotalAttributableBodsStandardised = [],
                StandardisedPopulationSize = ebdResultRecord.StandardisedPopulationSize,
                TotalPopulationAttributableFraction = totalPopulationAttributableFraction,
                TotalPopulationAttributableFractions = [],
                TotalPopulationShift = totalPopulationShift,
                TotalPopulationShifts = [],
            };
        }
    }
}


