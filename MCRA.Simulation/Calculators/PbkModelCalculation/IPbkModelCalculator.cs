using MCRA.General;
using MCRA.Simulation.Calculators.ExternalExposureCalculation;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using MCRA.Simulation.Objects;
using MCRA.Utils.ProgressReporting;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Calculators.PbkModelCalculation {
    public interface IPbkModelCalculator {

        IPbkModelInstance PbkModelInstance { get; }
        PbkSimulationSettings SimulationSettings { get; }
        Dictionary<ExposureRoute, double> AbsorptionFactors { get; }

        List<PbkSimulationOutput> Calculate(
            ICollection<(SimulatedIndividual Individual, List<IExternalIndividualDayExposure> IndividualDayExposures)> externalIndividualExposures,
            ExposureUnitTriple externalExposureUnit,
            ICollection<ExposureRoute> routes,
            ICollection<TargetUnit> targetUnits,
            IRandom generator,
            ProgressState progressState = null
        );
    }
}
