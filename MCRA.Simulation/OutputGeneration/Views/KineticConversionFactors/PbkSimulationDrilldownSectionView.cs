using System.Text;

namespace MCRA.Simulation.OutputGeneration.Views {
    public class PbkSimulationDrilldownSectionView
        : PbkSimulationSectionViewBase<PbkSimulationDrilldownSection, PbkSimulationDrilldownRecord> {

        public override void RenderSectionHtml(StringBuilder sb) {
            renderSimulationOutputs(sb, Model.Records);
        }

        protected override string getSimulationKey(PbkSimulationDrilldownRecord record)
            => $"{record.SubstanceCode}_{record.DoseRoute}_{record.SimulationId}";

        protected override string getSimulationTitle(PbkSimulationDrilldownRecord record)
            => $"{record.SubstanceName} - {record.DoseRoute} (#{record.SimulationId})";

        protected override string getSimulationDescription(PbkSimulationDrilldownRecord record)
            => $"PBK simulation output {record.SubstanceName}. {record.DoseRoute} dosing of {record.Dose:G3} {Model.DoseUnit}.";
    }
}
