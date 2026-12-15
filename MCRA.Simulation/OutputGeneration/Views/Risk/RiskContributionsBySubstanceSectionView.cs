using System.Text;
using MCRA.Simulation.OutputGeneration.Helpers;
using MCRA.Simulation.OutputGeneration.Helpers.HtmlBuilders;
using Microsoft.AspNetCore.Html;

namespace MCRA.Simulation.OutputGeneration.Views {
    public class RiskContributionsBySubstanceSectionView : SectionView<RiskContributionsBySubstanceSection> {
        public override void RenderSectionHtml(StringBuilder sb) {
            var hiddenProperties = new List<string>();
            var results = new List<RiskContributionBySubstanceRecord>();
            var isUncertainty = Model.ContributionRecords.FirstOrDefault()?.Contributions.Any() ?? false;
            if (isUncertainty) {
                hiddenProperties.Add(nameof(RiskContributionBySubstanceRecord.Contribution));
                results = [.. Model.ContributionRecords.Where(c => c.MeanContribution > 0)];
            } else {
                hiddenProperties.Add(nameof(RiskContributionBySubstanceRecord.LowerContributionPercentage));
                hiddenProperties.Add(nameof(RiskContributionBySubstanceRecord.UpperContributionPercentage));
                hiddenProperties.Add(nameof(RiskContributionBySubstanceRecord.MeanContribution));
                results = [.. Model.ContributionRecords.Where(c => c.Contribution > 0)];
            }
            if (Model.ContributionRecords.All(c => string.IsNullOrEmpty(c.BiologicalMatrix))) {
                hiddenProperties.Add(nameof(RiskContributionBySubstanceRecord.BiologicalMatrix));
            }
            var unstratifiedHiddenProperties = new List<string>(hiddenProperties) {
                "Stratification"
            };
            //Render HTML
            if (results.Count != 0) {
                var panelBuilder = new HtmlTabPanelBuilder();
                {
                    var groups = results
                        .Where(r => string.IsNullOrEmpty(r.Stratification))
                        .GroupBy(c => c.BiologicalMatrix)
                        .ToList();
                    if (groups.Count > 0) {
                        foreach (var group in groups) {
                            var unstratifiedRecords = group
                                .OrderByDescending(r => r.MeanContribution)
                                .ThenBy(r => r.Contribution)
                                .ToList();
                            var panelSb = new StringBuilder();
                            var chartCreator = new RiskContributionsBySubstancePieChartCreator($"{Model.SectionId}_{group.Key}", unstratifiedRecords, isUncertainty);
                            panelSb.AppendChart(
                                $"RiskContributionsBySubstanceTotal{group.Key}Chart",
                                chartCreator,
                                ChartFileType.Svg,
                                Model,
                                ViewBag,
                                chartCreator.Title,
                                true
                            );

                            panelSb.AppendDescriptionParagraph($"Total distribution {unstratifiedRecords.Count} substances.");
                            panelSb.AppendTable(
                                Model,
                                unstratifiedRecords,
                                $"RiskContributionsBySubstanceTotal{group.Key}Table",
                                ViewBag,
                                caption: $"Risk contributions by substance (total distribution).",
                                saveCsv: true,
                                displayLimit: 10,
                                hiddenProperties: unstratifiedHiddenProperties
                            );
                            panelBuilder.AddPanel(
                                id: $"RiskContributionsPanel_{group.Key}",
                                title: $"Contributions {group.Key}",
                                hoverText: $"Contributions {group.Key}",
                                content: new HtmlString(panelSb.ToString())
                            );
                        }
                    }
                }
                {
                    var groups = results
                        .Where(r => !string.IsNullOrEmpty(r.Stratification))
                        .GroupBy(c => c.BiologicalMatrix)
                        .ToList();
                    if (groups.Count > 0) {
                        foreach (var group in groups) {
                            var panelSb = new StringBuilder();
                            var stratifiedRecords = group
                                .OrderBy(r => r.Stratification)
                                .ThenBy(r => r.MeanContribution)
                                .ThenBy(r => r.Contribution)
                                .Cast<RiskContributionBySubstanceRecord>()
                                .ToList();

                            // Render stratified records
                            var barChartCreator = new RiskContributionBySubstanceTotalStackedBarChartCreator($"{Model.SectionId}_{group.Key}", stratifiedRecords, isUncertainty);
                            panelSb.AppendChart(
                                name: $"RiskContributionsBySubstanceTotalStratified{group.Key}Chart",
                                section: Model,
                                viewBag: ViewBag,
                                caption: barChartCreator.Title,
                                chartCreator: barChartCreator,
                                fileType: ChartFileType.Svg,
                                saveChartFile: true
                            );
                            panelSb.AppendTable(
                                Model,
                                stratifiedRecords,
                                $"RiskContributionsBySubstanceTotalStratified{group.Key}Table",
                                ViewBag,
                                caption: $"Risk contributions by substance (total distribution).",
                                saveCsv: true,
                                hiddenProperties: hiddenProperties
                            );
                            panelBuilder.AddPanel(
                                id: $"RiskContributionsStratified_{group.Key}",
                                title: $"Stratified contributions {group.Key}",
                                hoverText: $"Stratified contributions  {group.Key}\",",
                                content: new HtmlString(panelSb.ToString())
                            );
                        }
                    }
                    panelBuilder.RenderPanel(sb, collapseSingleTab: true);
                }
            } else {
                sb.AppendNotification("No positive exposures.");
            }
        }
    }
}
