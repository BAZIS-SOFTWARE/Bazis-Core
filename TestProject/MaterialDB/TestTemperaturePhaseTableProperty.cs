using MaterialDB.MaterialProperties;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestTemperaturePhaseTableProperty
    {
        [TestMethod]
        [DataRow(300.0, 0.25, 0.75, 17.5)]
        [DataRow(400.0, 0.25, 0.75, 35.0)]
        [DataRow(500.0, 0.0, 1.0, 60.0)]
        [DataRow(400.0, 0.25, 0.7499995, 34.99998)]
        [DataRow(400.0, 0.25, 0.7500005, 35.00002)]
        public void EvaluateInterpolatesEachPhaseAndUsesSuppliedFractions(double temperature, double firstFraction, double secondFraction, double expected)
        {
            var temperatures = new[] { 300.0, 500.0 };
            var values = new[,] { { 10.0, 20.0 }, { 30.0, 60.0 } };
            var property = new TemperaturePhaseTableProperty(temperatures, values);
            var state = new TestMetallState(temperature, firstFraction, secondFraction);

            Assert.AreEqual(2, property.PhaseCount);
            Assert.AreEqual(expected, property.Evaluate(state), 1e-12);
        }

        [TestMethod]
        public void PropertyOwnsTemperatureAxisAndValues()
        {
            var temperatures = new[] { 300.0, 500.0 };
            var values = new[,] { { 10.0, 20.0 }, { 30.0, 60.0 } };
            var property = new TemperaturePhaseTableProperty(temperatures, values);
            temperatures[0] = 400.0;
            values[0, 1] = 200.0;

            var state = new TestMetallState(300.0, 0.0, 1.0);
            Assert.AreEqual(20.0, property.Evaluate(state));
        }

        [TestMethod]
        [DataRow(1, 2)]
        [DataRow(2, 0)]
        public void ConstructorRejectsInvalidMatrixShape(int rowCount, int phaseCount)
        {
            var temperatures = new[] { 300.0, 500.0 };
            var values = new double[rowCount, phaseCount];

            var exception = Assert.ThrowsException<ArgumentException>(() => new TemperaturePhaseTableProperty(temperatures, values));
            Assert.AreEqual("values", exception.ParamName);
        }

        [TestMethod]
        [DataRow(300.0, 10.0, "temperatures")]
        [DataRow(500.0, double.NaN, "values")]
        public void ConstructorRejectsInvalidTemperatureOrValue(double secondTemperature, double firstValue, string expectedParameter)
        {
            var temperatures = new[] { 300.0, secondTemperature };
            var values = new[,] { { firstValue }, { 20.0 } };

            var exception = Assert.ThrowsException<ArgumentException>(() => new TemperaturePhaseTableProperty(temperatures, values));
            Assert.AreEqual(expectedParameter, exception.ParamName);
        }

        [TestMethod]
        public void EvaluateRejectsPhaseCountMismatch()
        {
            var temperatures = new[] { 300.0, 500.0 };
            var values = new[,] { { 10.0, 20.0 }, { 30.0, 60.0 } };
            var property = new TemperaturePhaseTableProperty(temperatures, values);
            var state = new TestMetallState(400.0, 1.0);

            var exception = Assert.ThrowsException<ArgumentException>(() => property.Evaluate(state));
            Assert.AreEqual("state", exception.ParamName);
        }

        [TestMethod]
        [DataRow(0.0, 0.0)]
        [DataRow(0.2, 0.2)]
        [DataRow(0.25, 0.749998)]
        [DataRow(0.25, 0.750002)]
        public void EvaluateRejectsFractionSumOutsideTolerance(double firstFraction, double secondFraction)
        {
            var temperatures = new[] { 300.0, 500.0 };
            var values = new[,] { { 10.0, 20.0 }, { 30.0, 60.0 } };
            var property = new TemperaturePhaseTableProperty(temperatures, values);
            var state = new TestMetallState(400.0, firstFraction, secondFraction);

            var exception = Assert.ThrowsException<ArgumentException>(() => property.Evaluate(state));
            Assert.AreEqual("state", exception.ParamName);
            StringAssert.Contains(exception.Message, "Phase fractions must sum to one");
        }
    }
}
