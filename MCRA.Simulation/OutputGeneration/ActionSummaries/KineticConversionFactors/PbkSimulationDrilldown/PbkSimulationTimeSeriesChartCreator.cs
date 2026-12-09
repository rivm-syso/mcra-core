using MCRA.Utils.ExtensionMethods;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace MCRA.Simulation.OutputGeneration {
    public class PbkSimulationTimeSeriesChartCreator : ReportLineChartCreatorBase {

        private readonly PbkSimulationDrilldownSection _section;
        private readonly PbkSimulationDrilldownRecord _drilldownRecord;
        private readonly PbkEndpointTimeSeriesRecord _timeSeriesRecord;

        public PbkSimulationTimeSeriesChartCreator(
            PbkSimulationDrilldownSection section,
            PbkSimulationDrilldownRecord drilldownRecord,
            PbkEndpointTimeSeriesRecord timeSeriesRecord
        ) {
            Width = 350;
            Height = 250;
            _section = section;
            _drilldownRecord = drilldownRecord;
            _timeSeriesRecord = timeSeriesRecord;
        }

        public override string Title => $"PBK simulation output {_timeSeriesRecord.EndpointName}";

        public override string ChartId {
            get {
                var pictureId = "CBA6F071-B26F-4518-9F78-F72627270860";
                return StringExtensions.CreateFingerprint(_section.SectionId + pictureId + _drilldownRecord.SimulationId + _timeSeriesRecord.EndpointCode);
            }
        }

        public override PlotModel Create() {
            var plotModel = createPlotModel(
                _drilldownRecord,
                _timeSeriesRecord,
                _section.IsLifetime,
                _section.NumberOfDaysSkipped
            );
            return plotModel;
        }

        private static PlotModel createPlotModel(
            PbkSimulationDrilldownRecord drilldownRecord,
            PbkEndpointTimeSeriesRecord timeSeriesRecord,
            bool isLifetime,
            int numberOfDaysSkipped
        ) {
            var plotModel = createDefaultPlotModel();

            var xValues = isLifetime
                ? timeSeriesRecord.OutputTimeSeries.Select(r => r.Time / 365D).ToList()
                : timeSeriesRecord.OutputTimeSeries.Select(r => r.Time).ToList();
            var yValues = timeSeriesRecord.OutputTimeSeries.Select(r => r.Value).ToList();

            // Time axis
            var xAxis = new LinearAxis() {
                Position = AxisPosition.Bottom,
                Title = isLifetime ? "Time (years)" : $"Time (days)",
                MajorGridlineStyle = LineStyle.Dash,
            };
            plotModel.Axes.Add(xAxis);

            // Y-axis
            var ytitle = $"{timeSeriesRecord.EndpointName} ({timeSeriesRecord.EndpointUnit})";
            var verticalAxis = createLinearAxis(ytitle);
            verticalAxis.Maximum = yValues.DefaultIfEmpty(1).Max() * 1.05;
            verticalAxis.Minimum = 0;
            plotModel.Axes.Add(verticalAxis);

            // Time series
            var series = new LineSeries() {
                Color = OxyColors.Red,
                MarkerType = MarkerType.None,
                StrokeThickness = 1.5,
            };
            for (var i = 0; i < xValues.Count; i++) {
                series.Points.Add(new DataPoint(xValues[i], yValues[i]));
            }
            plotModel.Series.Add(series);

            if (!isLifetime) {
                // Vertical burn-in period reference line
                var burnInPeriodLineAnnotation = new LineAnnotation() {
                    Type = LineAnnotationType.Vertical,
                    X = numberOfDaysSkipped,
                    LineStyle = LineStyle.Solid,
                    Color = OxyColors.Black,
                    StrokeThickness = 1
                };
                plotModel.Annotations.Add(burnInPeriodLineAnnotation);
            }
            return plotModel;
        }
    }
}
