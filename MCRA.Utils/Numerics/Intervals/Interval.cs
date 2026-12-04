using System.Globalization;

namespace MCRA.Utils.Numerics.Intervals {
    public class Interval(double lower, double upper, BoundType leftBoundType, BoundType rightBoundType) {

        public double Lower { get; set; } = lower;
        public double Upper { get; set; } = upper;
        public BoundType LeftBoundType { get; set; } = leftBoundType;
        public BoundType RightBoundType { get; set; } = rightBoundType;

        protected bool HasNoLower => double.IsNaN(Lower) || double.IsNegativeInfinity(Lower);
        protected bool HasNoUpper => double.IsNaN(Upper) || double.IsPositiveInfinity(Upper);

        public double Midpoint =>
            HasNoUpper && HasNoLower
                ? double.NaN
                : HasNoLower ? Upper
                    : HasNoUpper ? Lower
                    : (Upper + Lower) / 2;

        public bool IsWithinInterval(double x) {
            if (double.IsNaN(x)) {
                return false;
            }
            var isAboveLower = HasNoLower
             || (LeftBoundType == BoundType.Closed ? x >= Lower : x > Lower);
            var isBelowUpper = HasNoUpper
                || (RightBoundType == BoundType.Closed ? x <= Upper : x < Upper);
            return isAboveLower && isBelowUpper;
        }

        protected virtual bool PrintZeroLowerAsOpen => false;

        public override string ToString() {
            var leftClosed = LeftBoundType == BoundType.Closed;
            var rightClosed = RightBoundType == BoundType.Closed;
            var noLower = HasNoLower || (PrintZeroLowerAsOpen && Lower == 0D);
            var lower = Lower.ToString("G3", CultureInfo.InvariantCulture);
            var upper = Upper.ToString("G3", CultureInfo.InvariantCulture);

            return noLower
                    ? rightClosed
                    ? $"<= {upper}"
                    : $"< {upper}"
                : HasNoUpper
                    ? leftClosed
                        ? $">= {lower}"
                        : $"> {lower}"
                    : $"{(leftClosed ? "[" : "(")}{lower} - " +
                        $"{upper}{(rightClosed ? "]" : ")")}";
        }
    }
}
