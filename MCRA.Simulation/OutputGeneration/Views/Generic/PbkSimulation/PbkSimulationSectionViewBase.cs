using System.Text;
using MCRA.Simulation.OutputGeneration.Helpers;
using MCRA.Simulation.OutputGeneration.Helpers.HtmlBuilders;
using Microsoft.AspNetCore.Html;

namespace MCRA.Simulation.OutputGeneration.Views {
    public abstract class PbkSimulationSectionViewBase<TSection, TRecord> : SectionView<TSection>
        where TSection : PbkSimulationSectionBase
        where TRecord : PbkSimulationOutputRecord {

        protected virtual string getSimulationKey(TRecord record) => $"{Model.SectionId}_{record.SimulationId}";

        protected abstract string getSimulationTitle(TRecord record);

        protected abstract string getSimulationDescription(TRecord record);

        protected virtual string getInputExposureCaption() => "External exposure by route.";

        protected void renderSimulationOutputs(StringBuilder sb, IEnumerable<TRecord> records) {
            var panels = new HtmlTabPanelBuilder();
            foreach (var record in records) {
                var groupKey = getSimulationKey(record);
                var groupName = getSimulationTitle(record);
                var content = new StringBuilder();
                content.AppendDescriptionParagraph(getSimulationDescription(record));
                var availableTimeSeries = record.EndpointTimeSeries
                    .Where(r => r.OutputTimeSeries?.Count > 0)
                    .OrderBy(r => r.EndpointName)
                    .ToList();
                if (availableTimeSeries.Count == 0) {
                    content.AppendWarning("No PBK simulation time series are available for this simulation.");
                }
                content.Append("<div class=\"figure-container\">");
                foreach (var timeSeries in availableTimeSeries) {
                    var chart = new PbkSimulationTimeSeriesChartCreator(Model, record, timeSeries);
                    content.AppendChart(
                        $"PbkSimulationTimeSeriesChart_{groupKey}_{timeSeries.EndpointCode}",
                        chartCreator: chart,
                        fileType: ChartFileType.Svg,
                        section: Model,
                        viewBag: ViewBag,
                        saveChartFile: false
                    );
                }
                content.Append("</div>");
                if (record.InputExposures?.Count > 0) {
                    content.AppendTable(
                        Model,
                        record.InputExposures,
                        $"PbkSimulationInputExposures_{groupKey}",
                        ViewBag,
                        caption: getInputExposureCaption(),
                        saveCsv: true
                    );
                }
                if (record.Parameters != null) {
                    content.AppendTable(
                        Model,
                        record.Parameters,
                        $"PbkSimulationParameters_{groupKey}",
                        ViewBag,
                        caption: "Simulation specific parameter values.",
                        saveCsv: true
                    );
                }
                panels.AddPanel(
                    id: $"PbkSimulationDrilldownTab_{groupKey}",
                    title: groupName,
                    hoverText: $"PBK simulation output {groupName}",
                    content: new HtmlString(content.ToString())
                );
            }
            panels.RenderPanel(sb);
        }
    }
}
