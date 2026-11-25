using MCRA.General;
using MCRA.Simulation.Objects;

namespace MCRA.Simulation.Calculators.Stratification {

    public class TimepointStratificationLevel : IStratificationLevel {
        public IndividualTimePoint Timepoint { get; private set; }
        public string Code => Timepoint.Code;
        public string Name => Timepoint.Name;
        public TimepointStratificationLevel(IndividualTimePoint timepoint) {
            Timepoint = timepoint;
        }
    }

    /// <summary>
    /// Stratifier for stratification based on the timepoint assigned
    /// to the individuals.
    /// </summary>
    public class TimepointStratifier : ISimplePopulationStratifier {

        private readonly Dictionary<string, IStratificationLevel> _stratificationLevels;

        public OutputStratificationVariable StratificationVariable => OutputStratificationVariable.Timepoint;

        public TimepointStratifier(IEnumerable<IndividualTimePoint> timepoints) {
            _stratificationLevels = CreateLevels(timepoints);
        }

        /// <summary>
        /// Gets the stratification level of the individual.
        /// </summary>
        public IStratificationLevel GetLevel(SimulatedIndividual individual) {
            if (individual.Timepoint != null) {
                return _stratificationLevels.TryGetValue(individual.Timepoint.Code, out var val) ? val : null;
            }
            return null;
        }

        /// <summary>
        /// Creates a stratification level lookup dictionary for the provided timepoint.
        /// </summary>
        private static Dictionary<string, IStratificationLevel> CreateLevels(
            IEnumerable<IndividualTimePoint> timepoints
        ) {
            return timepoints.ToDictionary(
                r => r.Code,
                r => (IStratificationLevel)new TimepointStratificationLevel(r)
            );
        }
    }
}
