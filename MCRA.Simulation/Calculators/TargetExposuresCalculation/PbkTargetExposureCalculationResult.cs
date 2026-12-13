using MCRA.Data.Compiled.Objects;
using MCRA.Simulation.Calculators.PbkModelCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;

namespace MCRA.Simulation.Calculators.TargetExposuresCalculation {
    public class PbkTargetExposureCalculationResult {
        public Compound Substance { get; set; }
        public IPbkModelInstance PbkModelInstance { get; set; }

        /// <summary>Individual-day IDs are present for acute simulations and null for chronic simulations.</summary>
        public List<(int? SimulatedIndividualDayId, PbkSimulationOutput SimulationOutput)> PbkSimulationOutputs { get; set; }
    }
}
