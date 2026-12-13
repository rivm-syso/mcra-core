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
            if (Model.TimeCourseDrilldownRecords.All(r => r.Oral == null)) {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Oral));
            }
            if (Model.TimeCourseDrilldownRecords.All(r => r.Dermal == null)) {
                hiddenProperties.Add(nameof(PbkModelTimeCourseDrilldownRecord.Dermal));
            }
            if (Model.TimeCourseDrilldownRecords.All(r => r.Inhalation == null)) {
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

        protected override string getInputExposureCaption()
            => !Model.IsRankedByTargetExposure ? "External exposure by route."
                : Model.ExposureType == ExposureType.Acute ? "Individual-day external exposure by route."
                : "Average daily external exposure by route.";
    }
}
