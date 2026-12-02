using MCRA.Data.Compiled.Objects;
using MCRA.General;
using MCRA.Simulation.Calculators.ConsumerProductExposureCalculation;
using MCRA.Utils.Collections;
using MCRA.Utils.ExtensionMethods;
using MCRA.Utils.Hierarchies;

namespace MCRA.Simulation.OutputGeneration {
    public class ConsumerProductExposuresSectionBase : SummarySection {
        public override bool SaveTemporaryData => true;

        public SerializableDictionary<ExposureRoute, List<ConsumerProductExposureContributionRecord>> Records { get; set; } = [];

        public SerializableDictionary<ExposureRoute, List<ConsumerProductExposureContributionRecord>> HierarchicalNodes { get; set; } = [];

        /// <summary>
        /// Returns whether this section has hierarchical data or not.
        /// </summary>
        public bool HasHierarchicalData => HierarchicalNodes?.Count > 0;

        public void SummarizeChronic(
            ICollection<ConsumerProduct> allConsumerProducts,
            ICollection<ConsumerProductIndividualExposure> cpIndividualExposures,
            ICollection<Compound> substances,
            IDictionary<Compound, double> relativePotencyFactors,
            IDictionary<Compound, double> membershipProbabilities,
            ICollection<ExposureRoute> routes,
            double uncertaintyLowerBound,
            double uncertaintyUpperBound,
            bool isPerPerson
        ) {
            var cancelToken = ProgressState?.CancellationToken ?? new();
            if (!cpIndividualExposures.Any()) {
                return;
            }

            var individualCount = cpIndividualExposures
                .Select(c => c.SimulatedIndividual.Id)
                .ToHashSet()
                .Count();

            var sumSamplingWeights = cpIndividualExposures
                .Sum(c => c.SimulatedIndividual.SamplingWeight);

            if (sumSamplingWeights <= 0 || individualCount == 0) {
                return;
            }
            foreach (var route in routes) {
                var exposedIndividualsByProduct = cpIndividualExposures
                    .SelectMany(e => e.IntakesPerProduct
                        .Where(ipcp => ipcp.IntakesPerSubstance.TryGetValue(route, out var ips)
                            && ips.Any(c => c.EquivalentSubstanceAmount(
                                relativePotencyFactors[c.Compound],
                                membershipProbabilities[c.Compound]) > 0)
                            )
                        .Select(ipcp => (ProductCode: ipcp.Product.Code, IndividualId: e.SimulatedIndividual.Id)))
                    .ToLookup(x => x.ProductCode, x => x.IndividualId);


                var records = calculateRouteRecords(
                    cpIndividualExposures,
                    substances,
                    relativePotencyFactors,
                    membershipProbabilities,
                    route,
                    isPerPerson,
                    sumSamplingWeights,
                    individualCount,
                    cancelToken
                );
                foreach (var record in records) {
                    record.UncertaintyLowerBound = uncertaintyLowerBound;
                    record.UncertaintyUpperBound = uncertaintyUpperBound;
                }

                if (records.Count > 0) {
                    Records[route] = records;
                    HierarchicalNodes[route] = getHierarchicalRecords(
                        allConsumerProducts,
                        records,
                        exposedIndividualsByProduct,
                        route,
                        individualCount
                    );
                }
            }
        }

        public void SummarizeChronicUncertainty(
            ICollection<ConsumerProduct> allConsumerProducts,
            ICollection<ConsumerProductIndividualExposure> cpIndividualExposures,
            ICollection<Compound> substances,
            IDictionary<Compound, double> relativePotencyFactors,
            IDictionary<Compound, double> membershipProbabilities,
            ICollection<ExposureRoute> routes,
            bool isPerPerson
        ) {
            var cancelToken = ProgressState?.CancellationToken ?? new();
            var individualCount = cpIndividualExposures
                .Select(c => c.SimulatedIndividual.Id)
                .ToHashSet()
                .Count();

            var sumSamplingWeights = cpIndividualExposures
                .Sum(c => c.SimulatedIndividual.SamplingWeight);

            foreach (var route in routes) {
                // Only update routes that exist in the nominal run
                if (!Records.TryGetValue(route, out var nominalRecords)) {
                    continue;
                }

                var runRecords = (cpIndividualExposures.Any() && sumSamplingWeights > 0 && individualCount > 0)
                    ? calculateRouteRecords(
                        cpIndividualExposures,
                        substances,
                        relativePotencyFactors,
                        membershipProbabilities,
                        route,
                        isPerPerson,
                        sumSamplingWeights,
                        individualCount,
                        cancelToken
                    )
                    : [];

                var runContributionByCode = runRecords.ToDictionary(
                    r => r.ConsumerProductCode,
                    r => r.Contribution
                );

                // Always add a value (0d if absent in this run) so every record has the exact same number of bootstrap runs
                foreach (var record in nominalRecords) {
                    record.Contributions.Add(runContributionByCode.GetValueOrDefault(record.ConsumerProductCode, 0d));
                }
                if (HierarchicalNodes.TryGetValue(route, out var nominalHierarchicalNodes) && nominalHierarchicalNodes.Count > 0) {
                    var childrenByParentId = nominalRecords
                        .Concat(nominalHierarchicalNodes)
                        .Where(r => r.__IdParent != null)
                        .ToLookup(r => r.__IdParent!);

                    var visited = new HashSet<string>();

                    void AddRunContributionBottomUp(ConsumerProductExposureContributionRecord summaryNode) {
                        if (!visited.Add(summaryNode.__Id)) {
                            return;
                        }
                        var runSum = 0d;
                        foreach (var child in childrenByParentId[summaryNode.__Id]) {
                            if (child.__IsSummaryRecord) {
                                AddRunContributionBottomUp(child);
                            }
                            if (child.Contributions.Count > 0) {
                                runSum += child.Contributions[^1];
                            }
                        }
                        summaryNode.Contributions.Add(runSum);
                    }

                    foreach (var summaryNode in nominalHierarchicalNodes) {
                        AddRunContributionBottomUp(summaryNode);
                    }
                }
            }
        }

        private static List<ConsumerProductExposureContributionRecord> calculateRouteRecords(
            ICollection<ConsumerProductIndividualExposure> cpIndividualExposures,
            ICollection<Compound> substances,
            IDictionary<Compound, double> relativePotencyFactors,
            IDictionary<Compound, double> membershipProbabilities,
            ExposureRoute route,
            bool isPerPerson,
            double sumSamplingWeights,
            int individualCount,
            CancellationToken cancelToken
        ) {
            var totalIntake = substances.Sum(double (Compound substance) => {
                var factor = relativePotencyFactors[substance] * membershipProbabilities[substance];
                if (factor == 0) {
                    return 0d;
                }
                return factor * cpIndividualExposures.Sum(double (ConsumerProductIndividualExposure c) =>
                    c.GetExposure(route, substance, isPerPerson) * c.SimulatedIndividual.SamplingWeight);
            });

            if (totalIntake <= 0) {
                return [];
            }

            return cpIndividualExposures
                .AsParallel()
                .WithCancellation(cancelToken)
                .SelectMany(i => i.IntakesPerProduct,
                    (i, ipcp) => (
                        i.SimulatedIndividual,
                        IntakePerConsumerProduct: ipcp
                    ))
                .GroupBy(ipcp => (ipcp.SimulatedIndividual, ipcp.IntakePerConsumerProduct.Product))
                .Select(g => {
                    var massFactor = isPerPerson ? 1d : g.Key.SimulatedIndividual.BodyWeight;
                    var routeIntakes = g
                        .SelectMany(ipf => ipf.IntakePerConsumerProduct.IntakesPerSubstance.TryGetValue(route, out var list)
                            ? list
                            : [])
                        .ToList();
                    var intakePerMassUnit = routeIntakes.Sum(c =>
                        c.EquivalentSubstanceAmount(relativePotencyFactors[c.Compound], membershipProbabilities[c.Compound])) / massFactor;
                    return (
                        g.Key.SimulatedIndividual,
                        g.Key.Product,
                        IntakePerMassUnit: intakePerMassUnit,
                        Substances: routeIntakes.Select(c => c.Compound)
                    );
                })
                .GroupBy(ipcp => ipcp.Product)
                .Select(g => {
                    var positiveIntakes = g
                        .Where(c => c.IntakePerMassUnit > 0)
                        .ToList();
                    if (positiveIntakes.Count == 0) {
                        return null;
                    }
                    var total = positiveIntakes.Sum(ipf => ipf.IntakePerMassUnit * ipf.SimulatedIndividual.SamplingWeight);

                    return new ConsumerProductExposureContributionRecord {
                        __Id = g.Key.Code,
                        __IdParent = g.Key.Parent?.Code,
                        __IsSummaryRecord = false,
                        ConsumerProductCode = g.Key.Code,
                        ConsumerProductName = g.Key.Name,
                        ExposureRoute = route.GetDisplayName(),
                        Total = total / sumSamplingWeights,
                        Contribution = total / totalIntake,
                        Contributions = [],
                        FractionPositive = (double)positiveIntakes.Count / individualCount,
                        NumberOfSubstances = positiveIntakes.SelectMany(c => c.Substances).Distinct().Count(),
                        NumberOfIndividualDays = positiveIntakes.Count,
                    };
                })
                .OfType<ConsumerProductExposureContributionRecord>()
                .Where(c => c.Contribution > 0)
                .OrderByDescending(c => c.Contribution)
                .ToList();
        }

        /// <summary>
        /// Hierarchical consumer product records.
        /// </summary>
        private static List<ConsumerProductExposureContributionRecord> getHierarchicalRecords(
            ICollection<ConsumerProduct> allConsumerProducts,
            List<ConsumerProductExposureContributionRecord> records,
            ILookup<string, int> exposedIndividualsByProduct,
            ExposureRoute route,
            int individualCount
        ) {
            var productCodes = records
                .Select(r => r.ConsumerProductCode)
                .ToHashSet();
            var consumerProducts = allConsumerProducts
                .Where(p => productCodes.Contains(p.Code))
                .ToHashSet();
            var consumerProductHierarchy = HierarchyUtilities.BuildHierarchy(
                consumerProducts,
                allConsumerProducts,
                (ConsumerProduct f) => f.Code,
                (ConsumerProduct f) => f.Parent?.Code
            );
            var allConsumerProductSubTrees = consumerProductHierarchy.Traverse().ToList();
            var exposuresPerConsumerProductLookup = records.ToLookup(r => r.ConsumerProductCode);
            // Create summary records (only with positive exposure)
            var reusableSet = new HashSet<int>(); // Use the ID type from exposedIndividualsByProduct

            var hierarchicalNodes = allConsumerProductSubTrees
                .Where(n => n.Children.Any())
                .Select(n => {
                    var f = n.Node;
                    var allNodes = n.AllNodes().ToList();
                    var exposures = allNodes.SelectMany(r => exposuresPerConsumerProductLookup[r.Code]);
                    reusableSet.Clear();
                    //var uniqueIndividualsCount = allNodes
                    //    .SelectMany(node => exposedIndividualsByProduct[node.Code])
                    //    .Distinct()
                    //    .Count();
                    foreach (var node in allNodes) {
                        foreach (var individual in exposedIndividualsByProduct[node.Code]) {
                            reusableSet.Add(individual);
                        }
                    }
                    var uniqueIndividualsCount = reusableSet.Count;
                    return summarizeHierarchicalExposures(
                        f,
                        exposures,
                        route,
                        isSummaryRecord: true,
                        uniqueIndividualsCount,
                        individualCount
                    );
                })
                .Where(n => n.Contribution > 0)
                .ToList();
            var hierarchicalNodesByCode = hierarchicalNodes.ToDictionary(n => n.ConsumerProductCode);

            var childrenByParentCode = records
                .Where(r => r.__IdParent != null)
                .ToLookup(r => r.__IdParent!);

            var summaryChildrenByParentCode = hierarchicalNodes
                .Where(n => n.__IdParent != null)
                .ToLookup(n => n.__IdParent!);

            foreach (var product in records) {
                var oldCode = product.ConsumerProductCode;
                if (hierarchicalNodesByCode.TryGetValue(oldCode, out var node)) {
                    var newGroupCode = $"{oldCode}-group";
                    // Repair summary node and turn the original record into an 'unspecified' leaf node
                    node.ConsumerProductCode = newGroupCode;
                    node.__Id = newGroupCode;
                    product.__IdParent = newGroupCode;
                    product.ConsumerProductName += "-unspecified";
                    // Link both direct leaf children and any sub-summary nodes to the new group code
                    foreach (var child in childrenByParentCode[oldCode]) {
                        if (child != product) {
                            child.__IdParent = newGroupCode;
                        }
                    }
                    foreach (var subNode in summaryChildrenByParentCode[oldCode]) {
                        subNode.__IdParent = newGroupCode;
                    }
                }
            }
            return hierarchicalNodes;
        }

        private static ConsumerProductExposureContributionRecord summarizeHierarchicalExposures(
            ConsumerProduct consumerProduct,
            IEnumerable<ConsumerProductExposureContributionRecord> records,
            ExposureRoute route,
            bool isSummaryRecord,
            int uniqueIndividualsCount,
            int totalIndividualCount
        ) {
            var exposureList = records.ToList();
            return new ConsumerProductExposureContributionRecord {
                __Id = consumerProduct.Code,
                __IdParent = consumerProduct.Parent?.Code,
                __IsSummaryRecord = isSummaryRecord,
                ConsumerProductCode = consumerProduct.Code,
                ConsumerProductName = consumerProduct.Name,
                ExposureRoute = route.GetDisplayName(),
                Total = exposureList.Sum(r => r.Total),
                Contribution = exposureList.Sum(r => r.Contribution),
                Contributions = [],
                FractionPositive = (double)uniqueIndividualsCount / totalIndividualCount,
                NumberOfIndividualDays = uniqueIndividualsCount,
                NumberOfSubstances = exposureList.Max(r => r.NumberOfSubstances),
                UncertaintyLowerBound = exposureList.First().UncertaintyLowerBound,
                UncertaintyUpperBound = exposureList.First().UncertaintyUpperBound
            };
        }
    }
}