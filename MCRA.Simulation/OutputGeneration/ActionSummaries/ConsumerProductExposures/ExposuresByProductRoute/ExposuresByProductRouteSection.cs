using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.ConsumerProductExposureCalculation;
using MCRA.Utils.Collections;
using MCRA.Utils.ExtensionMethods;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.OutputGeneration.Generic.ExternalExposures.ExposuresByProductRoute {
    public class ExposuresByProductRouteSection : SummarySection {
        public override bool SaveTemporaryData => true;
        public List<ExposuresByProductRouteRecord> TableRecords { get; set; } = [];
        public SerializableDictionary<ExposureRoute, List<ExposuresByProductRoutePercentilesRecord>> BoxPlotRecords { get; set; } = [];
        public ExposureUnitTriple ExposureUnit { get; set; }
        public virtual string PictureId { get; } = "734f05a1-ae8d-491b-beea-9882600bc00c";

        public void Summarize(
            ICollection<ConsumerProductIndividualExposure> individualExposures,
            ICollection<ExposureRoute> routes,
            ICollection<ConsumerProduct> products,
            ICollection<Compound> substances,
            IDictionary<Compound, double> rpfs,
            IDictionary<Compound, double> memberships,
            bool isPerPerson,
            ExposureUnitTriple exposureUnit
        ) {
            rpfs = rpfs ?? substances.ToDictionary(r => r, r => 1D);
            memberships = memberships ?? substances.ToDictionary(r => r, r => 1D);
            ExposureUnit = exposureUnit;

            var cancelToken = ProgressState?.CancellationToken ?? new();
            var externalExposuresByRouteRecords = new List<ExposuresByProductRouteRecord>();
            foreach (var route in routes) {
                foreach (var product in products) {
                    cancelToken.ThrowIfCancellationRequested();
                    var records = getRecords(
                        route,
                        product,
                        individualExposures,
                        substances,
                        rpfs,
                        memberships,
                        isPerPerson,
                        exposureUnit
                    );

                    if (records != default) {
                        TableRecords.Add(records.tableRecord);
                        BoxPlotRecords.AddOrAppend(route, records.boxplotRecord);
                    }

                }
            }
            TableRecords = [.. TableRecords
                .OrderBy(r => r.ExposureRoute)
                .ThenBy(r => r.MeanAll)
                .ThenBy(r => r.ProductName)];
            BoxPlotRecords =
                new SerializableDictionary<ExposureRoute, List<ExposuresByProductRoutePercentilesRecord>>(
                    BoxPlotRecords.Keys
                        .OrderBy(r => r.GetShortDisplayName())
                        .ToDictionary(
                            k => k,
                            k => BoxPlotRecords[k]
                                .OrderByDescending(r => r.P90)
                                .ThenBy(r => r.ProductName)
                                .ToList()
                ));
        }

        private static (ExposuresByProductRouteRecord tableRecord, ExposuresByProductRoutePercentilesRecord boxplotRecord) getRecords(
            ExposureRoute route,
            ConsumerProduct product,
            ICollection<ConsumerProductIndividualExposure> individualExposures,
            ICollection<Compound> substances,
            IDictionary<Compound, double> rpfs,
            IDictionary<Compound, double> memberships,
            bool isPerPerson,
            ExposureUnitTriple exposureUnit
        ) {
            var activeSubstances = substances
                .Select(s => (Substance: s, Factor: rpfs[s] * memberships[s]))
                .Where(x => x.Factor > 0)
                .ToList();
            var allExposures = individualExposures
                .Select(e => {
                    var totalExposure = 0d;
                    var positiveSubstances = new HashSet<Compound>();
                    foreach (var (substance, factor) in activeSubstances) {
                        var exposure = e.GetExposure(product, route, substance, isPerPerson) * factor;
                        if (exposure > 0) {
                            totalExposure += exposure;
                            positiveSubstances.Add(substance);
                        }
                    }
                    return new {
                        e.SimulatedIndividual,
                        Exposure = totalExposure,
                        Substances = positiveSubstances,
                    };
                })
                .ToList();

            var positives = allExposures
                .Where(e => e.Exposure > 0)
                .ToList();
            if (positives.Count == 0) {
                return default;
            }

            var weightsAll = allExposures
               .Select(r => r.SimulatedIndividual.SamplingWeight)
               .ToList();
            var weightsPositives = positives
                .Where(r => r.Exposure > 0)
                .Select(r => r.SimulatedIndividual.SamplingWeight)
                .ToList();

            var percentilesAll = allExposures
                .Select(r => r.Exposure)
                .PercentilesWithSamplingWeights(
                    weightsAll,
                    BoxPlotChartCreatorBase.BoxPlotPercentages
                );
            var percentilesPositives = positives
                .Select(r => r.Exposure)
                .PercentilesWithSamplingWeights(
                    weightsPositives,
                    BoxPlotChartCreatorBase.BoxPlotPercentages
                );

            var sumAll = allExposures.Sum(c => c.Exposure * c.SimulatedIndividual.SamplingWeight);
            var sumPositives = positives.Sum(c => c.Exposure * c.SimulatedIndividual.SamplingWeight);

            var tableRecord = new ExposuresByProductRouteRecord {
                ExposureRoute = route.GetDisplayName(),
                ProductName = product.Name,
                ProductCode = product.Code,
                IndividualsWithPositiveExposure = positives.Count,
                MeanAll = sumAll / weightsAll.Sum(),
                MeanPositives = sumPositives / weightsPositives.Sum(),
                PercentagePositives = positives.Count * 100d / allExposures.Count,
                LowerPercentilePositives = percentilesPositives[2],
                MedianPositives = percentilesPositives[3],
                UpperPercentilePositives = percentilesPositives[4],
                LowerPercentileAll = percentilesAll[2],
                MedianAll = percentilesAll[3],
                UpperPercentileAll = percentilesAll[4],
                MedianAllUncertaintyValues = [],
                Unit = exposureUnit.GetShortDisplayName()
            };

            var p95Idx = BoxPlotChartCreatorBase.BoxPlotPercentages.Length - 1;
            var outliers = allExposures
                    .Where(c => c.Exposure > percentilesAll[4] + 3 * (percentilesAll[4] - percentilesAll[2])
                        || c.Exposure < percentilesAll[2] - 3 * (percentilesAll[4] - percentilesAll[2]))
                    .Select(c => c.Exposure)
                    .ToList();
            var productName = percentilesAll[p95Idx] > 0 ? product.Name : $"{product.Name} *";
            var boxplotRecordecord = new ExposuresByProductRoutePercentilesRecord() {
                ExposureRoute = route.GetShortDisplayName(),
                MinPositives = positives.Count != 0 ? positives.Min(p => p.Exposure) : double.NaN,
                MaxPositives = positives.Count != 0 ? positives.Max(p => p.Exposure) : double.NaN,
                ProductCode = product.Code,
                ProductName = productName,
                Percentiles = [.. percentilesAll],
                NumberOfPositives = positives.Count,
                Percentage = positives.Count * 100d / allExposures.Count,
                Unit = exposureUnit.GetShortDisplayName(),
                Outliers = outliers,
                NumberOfOutLiers = outliers.Count,
            };
            return (tableRecord, boxplotRecordecord);
        }
    }
}
