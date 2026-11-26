using MCRA.Utils.Numerics.Intervals;

namespace MCRA.Simulation.Calculators.EnvironmentalBurdenOfDiseaseCalculation {
    public class ExposureInterval(double lower, double upper, BoundType leftBoundType, BoundType rightBoundType, double average) : Interval(lower, upper, leftBoundType, rightBoundType) {
        protected override bool PrintZeroLowerAsOpen => true;
        public double Average { get; set; } = average;
    }
}
