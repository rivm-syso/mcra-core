using MCRA.Utils.ExtensionMethods;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace MCRA.Simulation.OutputGeneration {
    public class PbkSimulationTimeSeriesChartCreator : ReportLineChartCreatorBase {
        private readonly PbkSimulationSectionBase _section;
        private readonly PbkSimulationOutputRecord _drilldownRecord;
        private readonly PbkEndpointTimeSeriesRecord _timeSeriesRecord;

        public PbkSimulationTimeSeriesChartCreator(
            PbkSimulationSectionBase section,
            PbkSimulationOutputRecord drilldownRecord,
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
            var plotModel = createDefaultPlotModel();
            var xValues = _section.IsLifetime
                ? _timeSeriesRecord.OutputTimeSeries.Select(r => r.Time / 365D).ToList()
                : _timeSeriesRecord.OutputTimeSeries.Select(r => r.Time).ToList();
            var yValues = _timeSeriesRecord.OutputTimeSeries.Select(r => r.Value).ToList();
            plotModel.Axes.Add(new LinearAxis {
                Position = AxisPosition.Bottom,
                Title = _section.IsLifetime ? "Time (years)" : "Time (days)",
                MajorGridlineStyle = LineStyle.Dash,
            });
            var ytitle = $"{_timeSeriesRecord.EndpointName} ({_timeSeriesRecord.EndpointUnit})";
            var verticalAxis = createLinearAxis(ytitle);
            var maximum = yValues.DefaultIfEmpty(1).Max();
            if (_timeSeriesRecord.ReferenceValue.HasValue) {
                maximum = Math.Max(maximum, _timeSeriesRecord.ReferenceValue.Value);
            }
            verticalAxis.Maximum = maximum * 1.05;
            verticalAxis.Minimum = 0;
            plotModel.Axes.Add(verticalAxis);
            var series = new LineSeries {
                Color = OxyColors.Red,
                MarkerType = MarkerType.None,
                StrokeThickness = 1.5,
            };
            for (var i = 0; i < xValues.Count; i++) {
                series.Points.Add(new DataPoint(xValues[i], yValues[i]));
            }
            plotModel.Series.Add(series);
            if (_timeSeriesRecord.ReferenceValue.HasValue) {
                plotModel.Annotations.Add(new LineAnnotation {
                    Type = LineAnnotationType.Horizontal,
                    Y = _timeSeriesRecord.ReferenceValue.Value,
                    LineStyle = LineStyle.Solid,
                    Color = OxyColors.RoyalBlue,
                    StrokeThickness = 1.5
                });
            }
            if (!_section.IsLifetime) {
                plotModel.Annotations.Add(new LineAnnotation {
                    Type = LineAnnotationType.Vertical,
                    X = _section.NumberOfDaysSkipped,
                    LineStyle = LineStyle.Solid,
                    Color = OxyColors.Black,
                    StrokeThickness = 1
                });
            }
            return plotModel;
        }
    }
}
