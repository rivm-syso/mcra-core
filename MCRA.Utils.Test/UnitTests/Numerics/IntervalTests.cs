using System.Globalization;
using MCRA.Utils.Numerics.Intervals;

namespace MCRA.Utils.Test.Numerics.Intervals {
    [TestClass]
    public class IntervalTests {

        private const BoundType Open = BoundType.Open;
        private const BoundType Closed = BoundType.Closed;

        // Test subclass that opts in to printing a lower bound of 0 as open-ended,
        // like PercentileInterval and ExposureInterval do.
        private class ZeroOpenInterval(double lower, double upper, BoundType left, BoundType right)
            : Interval(lower, upper, left, right) {
            protected override bool PrintZeroLowerAsOpen => true;
        }

        [TestMethod]
        public void Interval_Constructor_ShouldSetProperties() {
            var interval = new Interval(10, 20, Open, Closed);

            Assert.AreEqual(10, interval.Lower);
            Assert.AreEqual(20, interval.Upper);
            Assert.AreEqual(Open, interval.LeftBoundType);
            Assert.AreEqual(Closed, interval.RightBoundType);
        }

        [TestMethod]
        public void Interval_ChangingProperties_ShouldChangeBehaviour() {
            var interval = new Interval(10, 20, Closed, Open);
            Assert.IsTrue(interval.IsWithinInterval(10));
            Assert.IsFalse(interval.IsWithinInterval(20));

            interval.LeftBoundType = Open;
            interval.RightBoundType = Closed;
            Assert.IsFalse(interval.IsWithinInterval(10));
            Assert.IsTrue(interval.IsWithinInterval(20));

            interval.Upper = 30;
            Assert.IsFalse(interval.IsWithinInterval(31));
            Assert.IsTrue(interval.IsWithinInterval(30));
        }

        [TestMethod]
        [DataRow(10.0, 20.0, 15.0)]
        [DataRow(5.0, 6.0, 5.5)]
        [DataRow(-10.0, 10.0, 0.0)]
        [DataRow(0.0, 20.0, 10.0)]
        public void Interval_Midpoint_BothBoundsFinite_ShouldReturnAverage(
            double lower, double upper, double expected
        ) {
            var interval = new Interval(lower, upper, Closed, Open);
            Assert.AreEqual(expected, interval.Midpoint, 1e-12);
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.NegativeInfinity)]
        public void Interval_Midpoint_NoLower_ShouldReturnUpper(double lower) {
            var interval = new Interval(lower, 20, Closed, Open);
            Assert.AreEqual(20, interval.Midpoint);
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        public void Interval_Midpoint_NoUpper_ShouldReturnLower(double upper) {
            var interval = new Interval(10, upper, Closed, Open);
            Assert.AreEqual(10, interval.Midpoint);
        }

        [TestMethod]
        [DataRow(double.NaN, double.NaN)]
        [DataRow(double.NegativeInfinity, double.PositiveInfinity)]
        [DataRow(double.NaN, double.PositiveInfinity)]
        [DataRow(double.NegativeInfinity, double.NaN)]
        public void Interval_Midpoint_NoBounds_ShouldReturnNaN(double lower, double upper) {
            var interval = new Interval(lower, upper, Closed, Open);
            Assert.IsTrue(double.IsNaN(interval.Midpoint));
        }

        [TestMethod]
        public void Interval_Midpoint_ShouldNotDependOnBoundTypes() {
            foreach (var left in new[] { Open, Closed }) {
                foreach (var right in new[] { Open, Closed }) {
                    Assert.AreEqual(15, new Interval(10, 20, left, right).Midpoint, 1e-12);
                }
            }
        }

        [TestMethod]
        // [10, 20)
        [DataRow(Closed, Open, 9.999, false)]
        [DataRow(Closed, Open, 10.0, true)]
        [DataRow(Closed, Open, 15.0, true)]
        [DataRow(Closed, Open, 19.999, true)]
        [DataRow(Closed, Open, 20.0, false)]
        // (10, 20]
        [DataRow(Open, Closed, 10.0, false)]
        [DataRow(Open, Closed, 10.001, true)]
        [DataRow(Open, Closed, 15.0, true)]
        [DataRow(Open, Closed, 20.0, true)]
        [DataRow(Open, Closed, 20.001, false)]
        // [10, 20]
        [DataRow(Closed, Closed, 9.999, false)]
        [DataRow(Closed, Closed, 10.0, true)]
        [DataRow(Closed, Closed, 15.0, true)]
        [DataRow(Closed, Closed, 20.0, true)]
        [DataRow(Closed, Closed, 20.001, false)]
        // (10, 20)
        [DataRow(Open, Open, 10.0, false)]
        [DataRow(Open, Open, 10.001, true)]
        [DataRow(Open, Open, 15.0, true)]
        [DataRow(Open, Open, 19.999, true)]
        [DataRow(Open, Open, 20.0, false)]
        public void Interval_IsWithinInterval_BoundedInterval(
            BoundType left, BoundType right, double x, bool expected
        ) {
            var interval = new Interval(10, 20, left, right);
            Assert.AreEqual(expected, interval.IsWithinInterval(x));
        }

        [TestMethod]
        [DataRow(Open, Open)]
        [DataRow(Open, Closed)]
        [DataRow(Closed, Open)]
        [DataRow(Closed, Closed)]
        public void Interval_IsWithinInterval_XIsNaN_ShouldBeFalse(BoundType left, BoundType right) {
            Assert.IsFalse(new Interval(10, 20, left, right).IsWithinInterval(double.NaN));
            Assert.IsFalse(new Interval(double.NaN, double.NaN, left, right).IsWithinInterval(double.NaN));
        }

        [TestMethod]
        [DataRow(Open, 0.0, false)]
        [DataRow(Open, 0.001, true)]
        [DataRow(Open, -1.0, false)]
        [DataRow(Closed, 0.0, true)]
        [DataRow(Closed, -0.001, false)]
        public void Interval_IsWithinInterval_LowerIsZero_ShouldBeRealBound(
            BoundType left, double x, bool expected
        ) {
            var interval = new Interval(0, 20, left, Open);
            Assert.AreEqual(expected, interval.IsWithinInterval(x));
        }

        [TestMethod]
        [DataRow(double.NaN, Closed, -1e12, true)]
        [DataRow(double.NaN, Closed, 20.0, true)]
        [DataRow(double.NaN, Closed, 20.1, false)]
        [DataRow(double.NaN, Open, 19.9, true)]
        [DataRow(double.NaN, Open, 20.0, false)]
        [DataRow(double.NegativeInfinity, Closed, -1e12, true)]
        [DataRow(double.NegativeInfinity, Closed, 20.0, true)]
        [DataRow(double.NegativeInfinity, Closed, 20.1, false)]
        [DataRow(double.NegativeInfinity, Open, 19.9, true)]
        [DataRow(double.NegativeInfinity, Open, 20.0, false)]
        public void Interval_IsWithinInterval_NoLowerBound(
            double lower, BoundType right, double x, bool expected
        ) {
            // Left bound type is irrelevant when there is no lower bound
            foreach (var left in new[] { Open, Closed }) {
                var interval = new Interval(lower, 20, left, right);
                Assert.AreEqual(expected, interval.IsWithinInterval(x), $"left = {left}");
            }
        }

        [TestMethod]
        [DataRow(double.NaN, Closed, 10.0, true)]
        [DataRow(double.NaN, Closed, 9.9, false)]
        [DataRow(double.NaN, Closed, 1e12, true)]
        [DataRow(double.NaN, Open, 10.0, false)]
        [DataRow(double.NaN, Open, 10.1, true)]
        [DataRow(double.PositiveInfinity, Closed, 10.0, true)]
        [DataRow(double.PositiveInfinity, Closed, 9.9, false)]
        [DataRow(double.PositiveInfinity, Closed, 1e12, true)]
        [DataRow(double.PositiveInfinity, Open, 10.0, false)]
        [DataRow(double.PositiveInfinity, Open, 10.1, true)]
        public void Interval_IsWithinInterval_NoUpperBound(
            double upper, BoundType left, double x, bool expected
        ) {
            // Right bound type is irrelevant when there is no upper bound
            foreach (var right in new[] { Open, Closed }) {
                var interval = new Interval(10, upper, left, right);
                Assert.AreEqual(expected, interval.IsWithinInterval(x), $"right = {right}");
            }
        }

        [TestMethod]
        [DataRow(double.NaN, double.NaN)]
        [DataRow(double.NegativeInfinity, double.PositiveInfinity)]
        public void Interval_IsWithinInterval_NoBounds_ShouldContainAllNumbers(double lower, double upper) {
            var interval = new Interval(lower, upper, Open, Open);

            Assert.IsTrue(interval.IsWithinInterval(-1e9));
            Assert.IsTrue(interval.IsWithinInterval(0));
            Assert.IsTrue(interval.IsWithinInterval(1e9));
            Assert.IsFalse(interval.IsWithinInterval(double.NaN));
        }

        [TestMethod]
        public void Interval_IsWithinInterval_AdjacentIntervals_ShouldPartitionValues() {
            // [0, 10) [10, 20) [20, NaN): every x >= 0 falls in exactly one interval
            var intervals = new[] {
                new Interval(0, 10, Closed, Open),
                new Interval(10, 20, Closed, Open),
                new Interval(20, double.NaN, Closed, Open),
            };

            foreach (var x in new[] { 0.0, 5.0, 10.0, 15.0, 20.0, 100.0 }) {
                Assert.ContainsSingle(i => i.IsWithinInterval(x), intervals, $"x = {x}");
            }
            Assert.AreEqual(0, intervals.Count(i => i.IsWithinInterval(-1)));
        }

        [TestMethod]
        [DataRow(Closed, Open, "[10 - 20)")]
        [DataRow(Open, Closed, "(10 - 20]")]
        [DataRow(Closed, Closed, "[10 - 20]")]
        [DataRow(Open, Open, "(10 - 20)")]
        public void Interval_ToString_BoundedInterval(BoundType left, BoundType right, string expected) {
            Assert.AreEqual(expected, new Interval(10, 20, left, right).ToString());
        }

        [TestMethod]
        [DataRow(double.NaN, Closed, "<= 20")]
        [DataRow(double.NaN, Open, "< 20")]
        [DataRow(double.NegativeInfinity, Closed, "<= 20")]
        [DataRow(double.NegativeInfinity, Open, "< 20")]
        public void Interval_ToString_NoLowerBound(double lower, BoundType right, string expected) {
            Assert.AreEqual(expected, new Interval(lower, 20, Closed, right).ToString());
        }

        [TestMethod]
        [DataRow(double.NaN, Closed, ">= 10")]
        [DataRow(double.NaN, Open, "> 10")]
        [DataRow(double.PositiveInfinity, Closed, ">= 10")]
        [DataRow(double.PositiveInfinity, Open, "> 10")]
        public void Interval_ToString_NoUpperBound(double upper, BoundType left, string expected) {
            Assert.AreEqual(expected, new Interval(10, upper, left, Open).ToString());
        }

        [TestMethod]
        [DataRow(Closed, Open, "[0 - 20)")]
        [DataRow(Open, Closed, "(0 - 20]")]
        public void Interval_ToString_LowerIsZero_ShouldPrintAsRealBound(
            BoundType left, BoundType right, string expected
        ) {
            Assert.AreEqual(expected, new Interval(0, 20, left, right).ToString());
        }

        [TestMethod]
        public void Interval_ToString_ShouldUseThreeSignificantDigits() {
            var interval = new Interval(12.3456, 78.9012, Closed, Open);
            Assert.AreEqual("[12.3 - 78.9)", interval.ToString());
        }

        [TestMethod]
        [DataRow(12.3456, 78.9012, Closed, Open, "[12.3 - 78.9)")]
        [DataRow(double.NaN, 78.9012, Closed, Closed, "<= 78.9")]
        [DataRow(double.NaN, 78.9012, Closed, Open, "< 78.9")]
        [DataRow(12.3456, double.NaN, Closed, Open, ">= 12.3")]
        [DataRow(12.3456, double.NaN, Open, Open, "> 12.3")]
        public void Interval_ToString_ShouldUseInvariantCulture(
            double lower, double upper, BoundType left, BoundType right, string expected
        ) {
            var originalCulture = CultureInfo.CurrentCulture;
            try {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-NL");
                Assert.AreEqual(expected, new Interval(lower, upper, left, right).ToString());
                Assert.AreEqual("< 78.9", new ZeroOpenInterval(0, 78.9012, Closed, Open).ToString());
            } finally {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestMethod]
        [DataRow(Closed, Open, "< 20")]
        [DataRow(Open, Open, "< 20")]
        [DataRow(Closed, Closed, "<= 20")]
        [DataRow(Open, Closed, "<= 20")]
        public void Interval_ToString_PrintZeroLowerAsOpen_LowerIsZero_ShouldPrintAsNoLower(
            BoundType left, BoundType right, string expected
        ) {
            Assert.AreEqual(expected, new ZeroOpenInterval(0, 20, left, right).ToString());
        }

        [TestMethod]
        public void Interval_ToString_PrintZeroLowerAsOpen_LowerIsNotZero_ShouldPrintNormally() {
            Assert.AreEqual("[10 - 20)", new ZeroOpenInterval(10, 20, Closed, Open).ToString());
            Assert.AreEqual(">= 10", new ZeroOpenInterval(10, double.NaN, Closed, Open).ToString());
        }

        [TestMethod]
        public void Interval_ToString_PrintZeroLowerAsOpen_ShouldNotChangeBehaviour() {
            // Only the printed form changes: 0 stays a real bound for the calculations
            var interval = new ZeroOpenInterval(0, 20, Closed, Open);

            Assert.AreEqual(10, interval.Midpoint, 1e-12);
            Assert.IsTrue(interval.IsWithinInterval(0));
            Assert.IsFalse(interval.IsWithinInterval(-1));
        }
    }
}

