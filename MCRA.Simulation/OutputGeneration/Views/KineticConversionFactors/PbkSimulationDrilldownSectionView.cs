using System.ComponentModel;
using System.Text;
using MCRA.Simulation.OutputGeneration.Helpers;
using MCRA.Simulation.OutputGeneration.Helpers.HtmlBuilders;
using Microsoft.AspNetCore.Html;

namespace MCRA.Simulation.OutputGeneration.Views {
    public class PbkSimulationDrilldownSectionView : SectionView<PbkSimulationDrilldownSection> {
        public override void RenderSectionHtml(StringBuilder sb) {
            var targetPanelBuilder = new HtmlTabPanelBuilder();
            {
                foreach (var drilldownRecord in Model.Records) {
                    var recordsGrouped = Model.Records
                        .GroupBy(r => (r.SimulationId, r.DoseRoute, r.SubstanceCode));
                    var groupKey = $"{drilldownRecord.SubstanceCode}_{drilldownRecord.DoseRoute}_{drilldownRecord.SimulationId}";
                    var groupName = $"{drilldownRecord.SubstanceName} - {drilldownRecord.DoseRoute} (#{drilldownRecord.SimulationId})";
                    var records = drilldownRecord.EndpointTimeSeries.OrderBy(r => r.EndpointName).ToList();
                    var tabSb = new StringBuilder();
                    tabSb.AppendDescriptionParagraph($"PBK simulation output {drilldownRecord.SubstanceName}. {drilldownRecord.DoseRoute} dosing of {drilldownRecord.Dose:G3} {Model.DoseUnit}.");
                    tabSb.Append("<div class=\"figure-container\">");
                    foreach (var timeSeriesRecord in records) {
                        var chartCreator = new PbkSimulationTimeSeriesChartCreator(Model, drilldownRecord, timeSeriesRecord);
                        tabSb.AppendChart(
                            $"PbkSimulationTimeSeriesChart_{groupKey}_{timeSeriesRecord.EndpointCode}",
                            chartCreator: chartCreator,
                            //caption: chartCreator.Title,
                            fileType: ChartFileType.Svg,
                            section: Model,
                            viewBag: ViewBag,
                            saveChartFile: false
                        );
                    }
                    tabSb.Append("</div>");
                    tabSb.AppendTable(
                        Model,
                        drilldownRecord.Parameters,
                        $"PbkSimulationParameters_{groupKey}",
                        ViewBag,
                        caption: "Simulation specific parameter values.",
                        saveCsv: true
                    );
                    targetPanelBuilder.AddPanel(
                        id: $"PbkSimulationDrilldownTab_{groupKey}",
                        title: $"{groupName}",
                        hoverText: $"PBK simulation output #{groupName}",
                        content: new HtmlString(tabSb.ToString())
                    );
                }
            }
            targetPanelBuilder.RenderPanel(sb);
        }
    }
}
