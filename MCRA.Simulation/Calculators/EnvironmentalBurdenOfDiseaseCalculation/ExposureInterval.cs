using MCRA.General;

namespace MCRA.Simulation.Calculators.EnvironmentalBurdenOfDiseaseCalculation {
    public struct ExposureInterval(double lower, double upper, double average, SubgroupIntervalBoundType subgroupIntervalBoundType) {
        public double Lower { get; set; } = lower;
        public double Upper { get; set; } = upper;
        public double Average { get; set; } = average;
        public SubgroupIntervalBoundType SubgroupIntervalBoundType { get; set; } = subgroupIntervalBoundType;

        public readonly double Midpoint =>
            double.IsNaN(Lower) || Lower == 0 ? Upper
            : double.IsNaN(Upper) ? Lower
            : (Upper + Lower) / 2;

        public bool IsWithinInterval(double x) {
            var hasNoLower = double.IsNaN(Lower) || Lower == 0;
            var hasNoUpper = double.IsNaN(Upper) || Upper == double.PositiveInfinity;
            if (SubgroupIntervalBoundType == SubgroupIntervalBoundType.LeftInclusive) {
                return (hasNoUpper || x < Upper) && (hasNoLower || x >= Lower);
            } else {
                return (hasNoUpper || x <= Upper) && (hasNoLower || x > Lower);
            }
        }

        public override readonly string ToString() {
            var isRightInclusive = SubgroupIntervalBoundType == SubgroupIntervalBoundType.RightInclusive;
            var hasNoLower = double.IsNaN(Lower) || Lower == 0;
            var hasNoUpper = double.IsNaN(Upper) || Upper == double.PositiveInfinity;

            var res = hasNoLower
                ? isRightInclusive ? $"<= {Upper:G3}" : $"< {Upper:G3}"
                : hasNoUpper
                    ? isRightInclusive ? $"> {Lower:G3}" : $">= {Lower:G3}"
                    : isRightInclusive ? $"({Lower:G3} - {Upper:G3}]" : $"[{Lower:G3} - {Upper:G3})";

            return res;
        }
    }
}
