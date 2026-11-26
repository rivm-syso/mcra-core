using MCRA.Utils.Numerics.Intervals;

namespace MCRA.Simulation.Calculators.EnvironmentalBurdenOfDiseaseCalculation {
    public class PercentileInterval(double lower, double upper, BoundType leftBoundType, BoundType rightBoundType) : Interval(lower, upper, leftBoundType, rightBoundType) {
        protected override bool PrintZeroLowerAsOpen => true;
        public double Percentage => (HasNoUpper ? 100 : Upper) - (HasNoLower ? 0 : Lower);
    }
}
