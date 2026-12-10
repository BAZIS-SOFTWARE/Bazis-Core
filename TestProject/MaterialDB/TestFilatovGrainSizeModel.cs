using MaterialDB.MaterialData;
using MaterialDB.Models;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public sealed class TestFilatovGrainSizeModel
    {
        [TestMethod]
        public void CalculatesAustenitizationTemperatureFromTheLegacyComposition()
        {
            var composition = new Dictionary<ChemElement, float>
            {
                [ChemElement.C] = 0.18f,
                [ChemElement.Si] = 0.5f,
                [ChemElement.Mn] = 1.5f,
                [ChemElement.Cr] = 0.3f,
                [ChemElement.Cu] = 0.55f,
                [ChemElement.Mo] = 0.1f,
                [ChemElement.Ni] = 0.5f,
                [ChemElement.V] = 0.12f,
                [ChemElement.Al] = 0.02f,
                [ChemElement.P] = 0.025f,
                [ChemElement.Ti] = 0.05f
            };
            var model = new FilatovGrainSizeModel(91184.078, 76671.0, 0.211, composition);

            Assert.AreEqual(778.054, model.AustenitizationTemperature, 1e-3);
        }

        [TestMethod]
        [DataRow(91184.078, 0.211, 3600.0, 1)]
        [DataRow(91184.078, 0.211, 3600.0, 16)]
        [DataRow(0.0, 0.01, 1.0, 8)]
        [DataRow(200000.0, 0.001, 5.0, 8)]
        [DataRow(0.0, 0.001, double.Epsilon, 8)]
        public void IsothermalGrowthFromZeroMatchesTheAnalyticalSolution(double activationEnergy, double exponent, double duration, int steps)
        {
            var composition = new Dictionary<ChemElement, float>();
            const double prefactor = 76671.0;
            const double temperature = 1000.0;
            var model = new FilatovGrainSizeModel(activationEnergy, prefactor, exponent, composition);
            var coefficient = prefactor * Math.Exp(-activationEnergy / (8.314 * (temperature + 273.15)));
            var expected = coefficient * Math.Pow(duration, exponent);

            var grainSize = model.Calc(0.0, temperature, temperature, duration, steps);

            Assert.AreEqual(expected, grainSize, expected * 1e-12);
        }

        [TestMethod]
        [DataRow(890.0, 930.0, 2.0, 1, 13.0)]
        [DataRow(890.0, 930.0, 2.0, 4, 13.0)]
        [DataRow(930.0, 890.0, 2.0, 4, 13.0)]
        [DataRow(910.0, 910.0, 2.0, 4, 16.0)]
        [DataRow(890.0, 910.0, 2.0, 1, 10.0)]
        [DataRow(909.0, 890.0, 2.0, 4, 10.0)]
        [DataRow(930.0, 940.0, 0.0, 1, 10.0)]
        public void GrowsOnlyDuringTheTimeAtOrAboveTheAustenitizationTemperature(double start, double end, double duration, int steps, double expected)
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new FilatovGrainSizeModel(0.0, 3.0, 1.0, composition);

            var grainSize = model.Calc(10.0, start, end, duration, steps);

            Assert.AreEqual(expected, grainSize, 1e-12);
        }

        [TestMethod]
        [DataRow(890.0, 930.0)]
        [DataRow(930.0, 890.0)]
        public void EvaluatesTheCoefficientAtTheMidpointOfTheActivePart(double start, double end)
        {
            var composition = new Dictionary<ChemElement, float>();
            const double activationEnergy = 90000.0;
            const double prefactor = 50.0;
            const double initialSize = 7.0;
            var model = new FilatovGrainSizeModel(activationEnergy, prefactor, 0.5, composition);
            var coefficient = prefactor * Math.Exp(-activationEnergy / (8.314 * (920.0 + 273.15)));
            var sizeSquared = initialSize * initialSize + coefficient * coefficient;
            var expected = Math.Sqrt(sizeSquared);

            var grainSize = model.Calc(initialSize, start, end, 2.0, 1);

            Assert.AreEqual(expected, grainSize, 1e-12);
        }

        [TestMethod]
        public void RefiningTheTimeStepImprovesAgreementWithTheReferenceIntegral()
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new FilatovGrainSizeModel(120000.0, 44000.0, 0.5, composition);

            var coarse = model.Calc(0.0, 910.0, 1300.0, 5.0, 1);
            var fine = model.Calc(0.0, 910.0, 1300.0, 5.0, 16);
            var reference = model.Calc(0.0, 910.0, 1300.0, 5.0, 1024);

            var coarseError = Math.Abs(coarse - reference);
            var fineError = Math.Abs(fine - reference);
            Assert.IsTrue(fineError < coarseError / 16.0);
        }

        [TestMethod]
        public void SharedModelKeepsSeparateGrainSizesAndResumesGrowthAfterCooling()
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new FilatovGrainSizeModel(0.0, 2.0, 1.0, composition);

            var firstPoint = model.Calc(5.0, 920.0, 920.0, 2.0, 2);
            var secondPoint = model.Calc(10.0, 940.0, 940.0, 1.0, 1);
            var cooled = model.Calc(firstPoint, 800.0, 700.0, 10.0, 4);
            var reheated = model.Calc(cooled, 930.0, 930.0, 2.0, 2);
            var repeated = model.Calc(5.0, 920.0, 920.0, 2.0, 2);

            Assert.AreEqual(9.0, firstPoint, 1e-12);
            Assert.AreEqual(12.0, secondPoint, 1e-12);
            Assert.AreEqual(firstPoint, cooled);
            Assert.AreEqual(13.0, reheated, 1e-12);
            Assert.AreEqual(firstPoint, repeated);
        }

        [TestMethod]
        [DataRow(-1.0, 1.0, 1.0, "activationEnergy")]
        [DataRow(double.PositiveInfinity, 1.0, 1.0, "activationEnergy")]
        [DataRow(0.0, 0.0, 1.0, "prefactor")]
        [DataRow(0.0, 1.0, 0.0, "timeExponent")]
        [DataRow(0.0, 1.0, double.NaN, "timeExponent")]
        public void RejectsInvalidModelParameters(double activationEnergy, double prefactor, double exponent, string parameterName)
        {
            var composition = new Dictionary<ChemElement, float>();

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => new FilatovGrainSizeModel(activationEnergy, prefactor, exponent, composition));

            Assert.AreEqual(parameterName, exception.ParamName);
        }

        [TestMethod]
        [DataRow(-0.1f)]
        [DataRow(float.NaN)]
        public void RejectsInvalidChemicalComposition(float carbon)
        {
            var composition = new Dictionary<ChemElement, float> { [ChemElement.C] = carbon };

            var exception = Assert.ThrowsException<ArgumentException>(() => new FilatovGrainSizeModel(0.0, 1.0, 1.0, composition));

            Assert.AreEqual("chemicalComposition", exception.ParamName);
        }

        [TestMethod]
        [DataRow(-1.0, 910.0, 910.0, 1.0, 1, "initialGrainSize")]
        [DataRow(1.0, -273.15, 910.0, 1.0, 1, "startTemperature")]
        [DataRow(1.0, 910.0, double.NaN, 1.0, 1, "endTemperature")]
        [DataRow(1.0, 910.0, 910.0, -1.0, 1, "timeStep")]
        [DataRow(1.0, 910.0, 910.0, 1.0, 0, "stepCount")]
        public void RejectsInvalidIntervalArguments(double initialGrainSize, double start, double end, double duration, int steps, string parameterName)
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new FilatovGrainSizeModel(0.0, 1.0, 1.0, composition);

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => model.Calc(initialGrainSize, start, end, duration, steps));

            Assert.AreEqual(parameterName, exception.ParamName);
        }
    }
}
