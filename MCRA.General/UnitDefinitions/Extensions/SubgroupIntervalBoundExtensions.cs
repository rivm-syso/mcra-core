using MCRA.Utils.Numerics.Intervals;

namespace MCRA.General {

    public static class SubgroupIntervalBoundExtensions {
        
        public static BoundType GetLeftBoundType(this SubgroupIntervalBoundType subgroupIntervalBoundType) {
            return subgroupIntervalBoundType switch {
                SubgroupIntervalBoundType.LeftInclusive => BoundType.Closed,
                SubgroupIntervalBoundType.RightInclusive => BoundType.Open,
                _ => throw new Exception($"Failed to extract left bound type."),
            };
        }
        public static BoundType GetRightBoundType(this SubgroupIntervalBoundType subgroupIntervalBoundType) {
            return subgroupIntervalBoundType switch {
                SubgroupIntervalBoundType.LeftInclusive => BoundType.Open,
                SubgroupIntervalBoundType.RightInclusive => BoundType.Closed,
                _ => throw new Exception($"Failed to extract right bound type."),
            };
        }
    }
}
