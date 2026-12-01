using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;

namespace MCRA.Simulation.OutputGeneration {

    public sealed class PbkModelsSummarySection : SummarySection {

        public List<PbkModelInstanceSummaryRecord> Records { get; set; } = [];

        /// <summary>
        /// Summarize kinetic model instances
        /// </summary>
        /// <param name="kineticModelInstances"></param>
        public void Summarize(
            ICollection<IPbkModelInstance> kineticModelInstances
        ) {
            var humanModels = kineticModelInstances.Where(r => r.IsHumanModel()).ToList();
            foreach (var model in humanModels) {
                var record = new PbkModelInstanceSummaryRecord() {
                    PbkModelInstanceName = model.Name,
                    PbkModelInstanceCode = model.Id,
                    PbkModelDefinitionCode = model.KineticModelDefinition?.Id,
                    PbkModelDefinitionName = model.KineticModelDefinition?.Name,
                    SubstanceCodes = model.OutputSubstances.Any()
                        ? string.Join(", ", model.OutputSubstances.Select(c => c.Code)) : string.Empty,
                    SubstanceNames = model.OutputSubstances.Any()
                        ? string.Join(", ", model.OutputSubstances.Select(c => c.Name)) : string.Empty,
                    Species = "Human",
                    InputSubstanceCodes = model.InputSubstance.Code,
                    InputSubstanceNames = model.InputSubstance.Name
                };
                Records.Add(record);
            }
        }
    }
}
