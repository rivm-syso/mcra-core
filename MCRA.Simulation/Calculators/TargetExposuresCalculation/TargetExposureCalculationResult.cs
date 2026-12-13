namespace MCRA.Simulation.Calculators.TargetExposuresCalculation {
    public class TargetExposureCalculationResult<TExposure> {
        public ICollection<TExposure> Exposures { get; set; }
        public List<PbkTargetExposureCalculationResult> PbkCalculationResults { get; set; }
    }
}
