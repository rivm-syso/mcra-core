using CommandLine;
using MCRA.General;
using MCRA.Utils.ExtensionMethods;
using OxyPlot;

namespace MCRA.Simulation.OutputGeneration.Generic.ExternalExposures.ExposuresByProductRoute {
    public class ExternalExposuresByProductRouteBoxPlotChartCreator : BoxPlotChartCreatorBase {

        private readonly List<ExposuresByProductRoutePercentilesRecord> _records;
        private readonly ExposureRoute _exposureRoute;
        private readonly ExposuresByProductRouteSection _section;
        private readonly ExposureUnitTriple _exposureUnit;

        public override string Title => $"Lower whiskers: p5, p10; box: p25, p50, p75; upper whiskers: p90 and p95.";

        public ExternalExposuresByProductRouteBoxPlotChartCreator(
            ExposuresByProductRouteSection section,
            List<ExposuresByProductRoutePercentilesRecord> records,
            ExposureRoute route,
            ExposureUnitTriple exposureUnit
        ) {
            _section = section;
            _records = records;
            _exposureRoute = route;
            _exposureUnit = exposureUnit;
            Width = 500;
            Height = 80 + Math.Max(_records.Count * _cellSize, 80);
        }

        public override string ChartId {
            get {
                return StringExtensions.CreateFingerprint(_section.SectionId + _section.PictureId + _exposureRoute.GetHashCode());
            }
        }

        public override PlotModel Create() {
            return create(
                [.. _records.Cast<BoxPlotChartRecord>()],
                $"Exposure ({_exposureUnit.GetShortDisplayName()})",
                false,
                true
            );
        }
    }
}
