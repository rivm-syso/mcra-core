using System.Text;
using MCRA.General;
using MCRA.Simulation.OutputGeneration.Helpers;

namespace MCRA.Simulation.OutputGeneration.Views {
    public class PbkModelTimeCourseSectionView
        : PbkSimulationSectionViewBase<PbkModelTimeCourseSection, PbkModelTimeCourseDrilldownRecord> {

        public override void RenderSectionHtml(StringBuilder sb) {
            if ((Model.TimeCourseDrilldownRecords?.Count ?? 0) == 0) {
                sb.AppendWarning("No PBK simulation time series are available.");
                return;
            }

            if (Model.IsRankedByTargetExposure) {
                var selectionUnit = Model.ExposureType == ExposureType.Acute ? "individual-days" : "individuals";
                sb.AppendDescriptionParagraph(
                    $"Drilldown of the top {Model.TimeCourseDrilldownRecords.Count} (of {Model.TotalCandidateCount} {selectionUnit}) with the highest internal exposure."
                );
            }

            var hiddenProperties = new List<string>();
            if (Model.TimeCourseDrilldownRecords.All(r => r.ExpressionType == null)) {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.ExpressionType));
            }
            var routes = new List<ExposureRoute>();
            if (Model.TimeCourseDrilldownRecords.Any(r => r.Oral != null)) {
                routes.Add(ExposureRoute.Oral);
            } else {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Oral));
            }
            if (Model.TimeCourseDrilldownRecords.Any(r => r.Dermal != null)) {
                routes.Add(ExposureRoute.Dermal);
            } else {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Dermal));
            }
            if (Model.TimeCourseDrilldownRecords.Any(r => r.Inhalation != null)) {
                routes.Add(ExposureRoute.Inhalation);
            } else {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Inhalation));
            }
            if (routes.Count <= 1) {
                // If only one route, then hide route-specific fields
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Oral));
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Dermal));
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Inhalation));
            }
            if (Model.TimeCourseDrilldownRecords.All(r => r.IndividualCode == null)) {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.IndividualCode));
            }
            if (Model.TimeCourseDrilldownRecords.All(r => r.Day == null)) {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Day));
            }
            if (Model.TimeCourseDrilldownRecords.All(r => double.IsNaN(r.Age))) {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Age));
            }

            sb.AppendTable(
                Model,
                Model.TimeCourseDrilldownRecords,
                $"PBKModelDrilldownTable_{Model.SubstanceName}",
                ViewBag,
                caption: $"Individual drilldown PBK model simulations {Model.SubstanceName}.",
                saveCsv: true,
                hiddenProperties: hiddenProperties
            );

            renderSimulationOutputs(sb, Model.TimeCourseDrilldownRecords);
        }

        protected override string getSimulationTitle(PbkModelTimeCourseDrilldownRecord record)
            => record.IndividualLabel;

        protected override string getSimulationDescription(PbkModelTimeCourseDrilldownRecord record)
            => $"PBK simulation output {Model.SubstanceName}. {record.IndividualLabel}.";
    }
}
