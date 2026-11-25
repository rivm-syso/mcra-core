using MCRA.Simulation.Objects;
using MCRA.Simulation.Calculators.HumanMonitoringSampleCompoundCollections;
using MCRA.Data.Compiled.Objects;

namespace MCRA.Simulation.Calculators.HumanMonitoringCalculation.IndividualDaysGenerator {
    internal static class HbmIndividualDaysGenerator {

        public static IEnumerable<SimulatedIndividualDay> CreateSimulatedIndividualDays(
            ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections,
            bool splitTimepoints
        ) {
            var result = splitTimepoints
                ? createByTimepoint(hbmSampleSubstanceCollections)
                : create(hbmSampleSubstanceCollections);
            return result;
        }

        private static IEnumerable<SimulatedIndividualDay> create(ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections) {
            var sims = new Dictionary<int, SimulatedIndividual>();
            var individualDays = hbmSampleSubstanceCollections
                .SelectMany(r => r.HumanMonitoringSampleSubstanceRecords
                    .Select(r => (r.SimulatedIndividualId, r.Day, r.Individual))
                )
                .Distinct()
                .Select((r, ix) => {
                    if (!sims.TryGetValue(r.SimulatedIndividualId, out var sim)) {
                        sim = new(r.Individual, r.SimulatedIndividualId);
                        sims.Add(r.SimulatedIndividualId, sim);
                    }
                    var simDay = new SimulatedIndividualDay(sim) {
                        SimulatedIndividualDayId = ix,
                        Day = r.Day
                    };
                    return simDay;
                }
            );
            return individualDays;
        }

        private static IEnumerable<SimulatedIndividualDay> createByTimepoint(ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections) {
            var individualIdIndex = 0;
            var timePoints = new Dictionary<string, IndividualTimePoint>();
            var sims = new Dictionary<(int, HumanMonitoringTimepoint), SimulatedIndividual>();
            var individualDays = hbmSampleSubstanceCollections
                .SelectMany(r => r.HumanMonitoringSampleSubstanceRecords
                    .Select(r => (r.SimulatedIndividualId, r.Day, r.Individual, r.HumanMonitoringSample.TimePoint))
                )
                .Distinct()
                .Select((r, ix) => {
                    if (!timePoints.TryGetValue(r.TimePoint.Code, out var timePoint)) {
                        timePoint = new IndividualTimePoint(r.TimePoint.Code, r.TimePoint.Name);
                        timePoints.Add(timePoint.Code, timePoint);
                    }
                    if (!sims.TryGetValue((r.SimulatedIndividualId, r.TimePoint), out var sim)) {
                        sim = new(r.Individual, individualIdIndex++) {
                            Timepoint = timePoint
                        };
                        sims.Add((r.SimulatedIndividualId, r.TimePoint), sim);
                    }
                    var simDay = new SimulatedIndividualDay(sim) {
                        SimulatedIndividualDayId = ix,
                        Day = r.Day
                    };
                    return simDay;
                }
            );
            return individualDays;
        }
    }
}
