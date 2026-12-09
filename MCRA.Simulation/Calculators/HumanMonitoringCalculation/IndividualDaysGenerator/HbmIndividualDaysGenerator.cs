using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.HumanMonitoringSampleCompoundCollections;
using MCRA.Simulation.Objects;

namespace MCRA.Simulation.Calculators.HumanMonitoringCalculation.IndividualDaysGenerator {
    internal static class HbmIndividualDaysGenerator {

        public static List<SimulatedIndividualDay> CreateSimulatedIndividualDays(
            ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections,
            HbmTimePointResolutionMethod hbmTimePointResolutionMethod,
            bool timePointAnalysis
        ) {
            var result = hbmTimePointResolutionMethod switch {
                HbmTimePointResolutionMethod.StudyTimePoint when timePointAnalysis 
                    => createByTimepoint(hbmSampleSubstanceCollections),
                HbmTimePointResolutionMethod.SamplingYear when timePointAnalysis 
                    => createBySamplingYear(hbmSampleSubstanceCollections),
                _ => create(hbmSampleSubstanceCollections)
            };

            return result;
        }

        private static List<SimulatedIndividualDay> create(
            ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections
        ) {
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
                )
                .ToList();
            return individualDays;
        }

        private static List<SimulatedIndividualDay> createByTimepoint(
            ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections
        ) {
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
                })
                .ToList();
            return individualDays;
        }

        private static List<SimulatedIndividualDay> createBySamplingYear(
            ICollection<HumanMonitoringSampleSubstanceCollection> hbmSampleSubstanceCollections
        ) {
            var individualIdIndex = 0;
            var timePoints = new Dictionary<int, IndividualTimePoint>();
            var sims = new Dictionary<(int, int), SimulatedIndividual>();
            var individualDays = hbmSampleSubstanceCollections
                .SelectMany(r => r.HumanMonitoringSampleSubstanceRecords
                    .Select(r => (r.SimulatedIndividualId, r.Day, r.Individual, Year: (int)r.HumanMonitoringSample.DateSampling?.Year))
                )
                .Distinct()
                .Select((r, ix) => {
                    if (!timePoints.TryGetValue(r.Year, out var timePoint)) {
                        timePoint = new IndividualTimePoint(r.Year.ToString(), r.Year.ToString());
                        timePoints.Add(r.Year, timePoint);
                    }
                    if (!sims.TryGetValue((r.SimulatedIndividualId, r.Year), out var sim)) {
                        sim = new(r.Individual, individualIdIndex++) {
                            Timepoint = timePoint
                        };
                        sims.Add((r.SimulatedIndividualId, r.Year), sim);
                    }
                    var simDay = new SimulatedIndividualDay(sim) {
                        SimulatedIndividualDayId = ix,
                        Day = r.Day
                    };
                    return simDay;
                })
                .ToList();
            return individualDays;
        }
    }
}
