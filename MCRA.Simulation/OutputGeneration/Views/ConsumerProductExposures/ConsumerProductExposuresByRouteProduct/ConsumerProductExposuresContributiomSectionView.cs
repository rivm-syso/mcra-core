using System.Text;
using MCRA.Simulation.OutputGeneration.Helpers;
using MCRA.Simulation.OutputGeneration.Helpers.HtmlBuilders;
using MCRA.Utils.ExtensionMethods;
using MCRA.Utils.Hierarchies;
using Microsoft.AspNetCore.Html;

namespace MCRA.Simulation.OutputGeneration.Views {
    public class ConsumerProductExposuresContributionSectionView : SectionView<ConsumerProductExposuresContributionSection> {
        public override void RenderSectionHtml(StringBuilder sb) {

            var hiddenProperties = new List<string>();

            var isUncertainty = Model.Records.SelectMany(c => c.Value).FirstOrDefault()?.Contributions.Any() ?? false;
            if (!isUncertainty) {
                hiddenProperties.Add(nameof(ConsumerProductExposureContributionRecord.LowerContributionPercentage));
                hiddenProperties.Add(nameof(ConsumerProductExposureContributionRecord.UpperContributionPercentage));
                hiddenProperties.Add(nameof(ConsumerProductExposureContributionRecord.MeanContribution));
            } else {
                hiddenProperties.Add(nameof(ConsumerProductExposureContributionRecord.ContributionPercentage));
            }

            // route panel builder
            var routePanelBuilder = new HtmlTabPanelBuilder();

            foreach (var item in Model.Records) {
                var routeName = item.Key.GetDisplayName();
                var records = item.Value;
                var routeSb = new StringBuilder();

                if (records.Any(r => r.Total > 0)) {
                    routeSb.AppendDescriptionParagraph($"Total {records.Count} consumer products.");

                    if (Model.HasHierarchicalData && Model.HierarchicalNodes.TryGetValue(item.Key, out var hierarchicalNodes)) {
                        var nodes = hierarchicalNodes.Union(records).ToList();

                        var hierarchicalRecords = HierarchyUtilities
                            .BuildHierarchy(records, nodes, f => f.__Id, f => f.__IdParent)
                            .ToList();

                        string orderByExtractor(ConsumerProductExposureContributionRecord f) {
                            if (f.__IsSummaryRecord) {
                                return "2" + f.ConsumerProductName;
                            } else if (f.__Id != null) {
                                return "1" + f.ConsumerProductName;
                            } else {
                                return "0" + f.ConsumerProductName;
                            }
                        }
                        var sortedHierarchicalRecords = hierarchicalRecords.GetTreeOrderedList(orderByExtractor).ToList();

                        // Get contributions per hierarchical level
                        var allSubTrees = hierarchicalRecords.Traverse();
                        var selectedIds = allSubTrees
                            .Where(c => string.IsNullOrEmpty(c.Node.__IdParent))
                            .Select(c => c.Node.__Id)
                            .ToList();
                        var resultsCollection = new List<List<ConsumerProductExposureContributionRecord>>();
                        while (selectedIds.Count != 0) {
                            var treeResults = allSubTrees
                                .Where(c => selectedIds.Contains(c.Node.__Id))
                                .Select(c => c.Node)
                                .ToList();
                            resultsCollection.Add(treeResults);
                            selectedIds = allSubTrees
                                .Where(c => selectedIds.Contains(c.Node.__IdParent))
                                .Select(c => c.Node.__Id)
                                .ToList();
                        }

                        // Inner panel builder for hierarchies
                        var counter = 0;
                        var hierarchyPanelBuilder = new HtmlTabPanelBuilder();
                        foreach (var results in resultsCollection) {
                            var title = counter == 0
                                ? "Main level"
                                : $"Hierarchy level {counter}";
                            var caption = resultsCollection.Count == 1
                                    ? $"{routeName} exposures by product"
                                    : counter == 0
                                        ? $"{routeName} exposures by product (n = {results.Count})."
                                        : $"{routeName} exposures by product {counter} (n = {results.Count}).";

                            hierarchyPanelBuilder.AddPanel(
                                id: $"route-{routeName}-level-{counter}",
                                title: title,
                                hoverText: $"Hierarchy level {counter}",
                                content: ChartHelpers.Chart(
                                    $"TotalDistributionConsumerProduct{routeName}Chart{counter}",
                                    Model,
                                    ViewBag,
                                    new ConsumerProductExposuresContributionPieChartCreator($"{Model.SectionId}{routeName}", results, isUncertainty, counter: counter),
                                    ChartFileType.Svg,
                                    true,
                                    caption
                                )
                            );
                            counter++;
                        }
                        hierarchyPanelBuilder.RenderPanel(routeSb, collapseSingleTab: true);

                        routeSb.AppendTable(
                             Model,
                             sortedHierarchicalRecords,
                             $"TotalDistributionConsumerProduct{routeName}Table",
                             ViewBag,
                             "__Id",
                             "__IdParent",
                             "__IsSummaryRecord",
                             caption: "Exposure statistics for consumer products (total distribution).",
                             saveCsv: true,
                             displayLimit: 20,
                             hiddenProperties: hiddenProperties,
                             isHierarchical: true
                        );
                    } else {
                        if (records.Count > 1) {
                            var chartCreator = new ConsumerProductExposuresContributionPieChartCreator($"{Model.SectionId}{routeName}", records, isUncertainty);
                            routeSb.AppendChart(
                                $"TotalDistributionConsumerProduct{routeName}Chart",
                                chartCreator,
                                ChartFileType.Svg,
                                Model,
                                ViewBag,
                                chartCreator.Title,
                                true
                            );
                        }

                        routeSb.AppendTable(
                            Model,
                            records,
                            $"TotalDistributionConsumerProduct{routeName}Table",
                            ViewBag,
                            caption: "Exposure statistics for consumer products (total distribution).",
                            saveCsv: true,
                            displayLimit: 20,
                            hiddenProperties: hiddenProperties
                        );
                    }
                } else {
                    routeSb.AppendParagraph("No positive exposures found", "warning");
                }

                routePanelBuilder.AddPanel(
                    id: $"route-{routeName}",
                    title: routeName,
                    hoverText: $"Exposure route: {routeName}",
                    content: new HtmlString(routeSb.ToString())
                );
            }
            routePanelBuilder.RenderPanel(sb);
        }
    }
}
