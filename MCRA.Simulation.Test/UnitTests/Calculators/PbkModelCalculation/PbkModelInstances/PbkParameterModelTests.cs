using MCRA.General;
using MCRA.Simulation.Calculators.PbkModelCalculation.PbkModelInstances;
using MCRA.Utils.Statistics;

namespace MCRA.Simulation.Test.UnitTests.Calculators.PbkModelCalculation.PbkModelInstances {

    [TestClass]
    public class PbkParameterModelTests {

        private const double _nominal = 10d;

        [TestMethod]
        public void PbkParameterModel_ValueOnly_IsConstant() {
            var model = new PbkParameterModel(_nominal);
            var random = new McraRandomGenerator(1);
            Assert.IsFalse(model.HasVariability);
            Assert.IsFalse(model.HasUncertainty);
            Assert.AreEqual(_nominal, model.GetNominalValue());
            Assert.AreEqual(_nominal, model.Sample(random));
            model.ResampleDistributionParameters(random);
            Assert.AreEqual(_nominal, model.GetNominalValue());
            Assert.AreEqual(_nominal, model.Sample(random));
        }

        [TestMethod]
        [DataRow(PbkModelParameterDistributionType.Deterministic)]
        [DataRow(PbkModelParameterDistributionType.Unspecified)]
        public void PbkParameterModel_NonStochasticType_IgnoresCvs(PbkModelParameterDistributionType type) {
            var model = new PbkParameterModel(type, _nominal, 0.3, 0.2);
            var random = new McraRandomGenerator(1);
            Assert.IsFalse(model.HasVariability);
            Assert.IsFalse(model.HasUncertainty);
            model.ResampleDistributionParameters(random);
            Assert.AreEqual(_nominal, model.GetNominalValue());
            Assert.AreEqual(_nominal, model.Sample(random));
        }

        [TestMethod]
        [DataRow(PbkModelParameterDistributionType.LogNormal)]
        [DataRow(PbkModelParameterDistributionType.Normal)]
        public void PbkParameterModel_NullCvs_IsConstant(PbkModelParameterDistributionType type) {
            var model = new PbkParameterModel(type, _nominal, null, null);
            var random = new McraRandomGenerator(1);
            Assert.IsFalse(model.HasVariability);
            Assert.IsFalse(model.HasUncertainty);
            model.ResampleDistributionParameters(random);
            Assert.AreEqual(_nominal, model.GetNominalValue());
            Assert.AreEqual(_nominal, model.Sample(random));
        }

        [TestMethod]
        [DataRow(PbkModelParameterDistributionType.LogNormal)]
        [DataRow(PbkModelParameterDistributionType.Normal)]
        public void PbkParameterModel_VariabilityOnly_SamplesVaryAndResampleIsNoOp(PbkModelParameterDistributionType type) {
            var model = new PbkParameterModel(type, _nominal, 0.2, null);
            var random = new McraRandomGenerator(1);
            Assert.IsTrue(model.HasVariability);
            Assert.IsFalse(model.HasUncertainty);

            var samples = Enumerable.Range(0, 5000).Select(_ => model.Sample(random)).ToList();
            Assert.IsGreaterThan(1, samples.Distinct().Count());
            Assert.AreEqual(_nominal, samples.Average(), 0.2);

            model.ResampleDistributionParameters(random);
            Assert.AreEqual(_nominal, model.GetNominalValue());
        }

        [TestMethod]
        [DataRow(PbkModelParameterDistributionType.LogNormal)]
        [DataRow(PbkModelParameterDistributionType.Normal)]
        public void PbkParameterModel_UncertaintyOnly_ResamplesNominalAndSampleIsNominal(PbkModelParameterDistributionType type) {
            var model = new PbkParameterModel(type, _nominal, null, 0.2);
            var random = new McraRandomGenerator(1);
            Assert.IsFalse(model.HasVariability);
            Assert.IsTrue(model.HasUncertainty);
            Assert.AreEqual(_nominal, model.GetNominalValue());

            var nominals = new List<double>();
            for (var i = 0; i < 5000; i++) {
                model.ResampleDistributionParameters(random);
                nominals.Add(model.GetNominalValue());
                Assert.AreEqual(model.GetNominalValue(), model.Sample(random));
            }
            Assert.IsGreaterThan(1, nominals.Distinct().Count());
            Assert.AreEqual(_nominal, nominals.Average(), 0.2);
        }

        [TestMethod]
        [DataRow(PbkModelParameterDistributionType.LogNormal)]
        [DataRow(PbkModelParameterDistributionType.Normal)]
        public void PbkParameterModel_VariabilityAndUncertainty_SamplesCenterOnResampledNominal(PbkModelParameterDistributionType type) {
            var model = new PbkParameterModel(type, _nominal, 0.1, 0.3);
            var random = new McraRandomGenerator(1);
            Assert.IsTrue(model.HasVariability);
            Assert.IsTrue(model.HasUncertainty);

            model.ResampleDistributionParameters(random);
            var newNominal = model.GetNominalValue();
            Assert.AreNotEqual(_nominal, newNominal);

            var samples = Enumerable.Range(0, 5000).Select(_ => model.Sample(random)).ToList();
            Assert.AreEqual(newNominal, samples.Average(), 0.05 * newNominal);
        }

        [TestMethod]
        public void PbkParameterModel_Resample_IsBasedOnOriginalNominal() {
            var model = new PbkParameterModel(PbkModelParameterDistributionType.LogNormal, _nominal, null, 0.1);
            var random = new McraRandomGenerator(1);
            var nominals = Enumerable.Range(0, 5000).Select(_ => {
                model.ResampleDistributionParameters(random);
                return model.GetNominalValue();
            }).ToList();
            // Independent draws around the original nominal; a random walk would drift away
            Assert.AreEqual(_nominal, nominals.Average(), 0.2);
            var mean = nominals.Average();
            var sd = Math.Sqrt(nominals.Sum(v => (v - mean) * (v - mean)) / (nominals.Count - 1));
            Assert.AreEqual(0.1, sd / mean, 0.01);
        }

        [TestMethod]
        public void PbkParameterModel_UnsupportedDistributionWithCv_Throws() {
            Assert.ThrowsExactly<Exception>(() =>
                new PbkParameterModel((PbkModelParameterDistributionType)999, _nominal, 0.2, null)
            );
        }
    }
}
