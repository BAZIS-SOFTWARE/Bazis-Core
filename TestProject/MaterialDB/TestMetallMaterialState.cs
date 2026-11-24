using MaterialDB.Core;
using MaterialDB.MaterialData.MetallurgicalData;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestMetallMaterialState
    {
        [TestMethod]
        public void PointsCopyInitialFractionsAndUpdateIndependently()
        {
            var phases = new[] { new PhaseDefinition("Ferrite", 0.75), new PhaseDefinition("Pearlite", 0.25) };
            var firstPoint = new TestMetallState(300.0, phases);
            var secondPoint = new TestMetallState(310.0, phases);
            var firstPointBuffer = firstPoint.PhaseFractions;
            var fractions = new[] { 0.25, 0.75 };

            firstPoint.Update(400.0, fractions);
            fractions[0] = 1.0;

            Assert.AreEqual(firstPointBuffer, firstPoint.PhaseFractions);
            Assert.AreEqual(0.25, firstPoint.PhaseFractions.Span[0]);
            Assert.AreEqual(0.75, firstPoint.PhaseFractions.Span[1]);
            Assert.AreEqual(400.0, firstPoint.Temperature);
            Assert.AreEqual(0.75, secondPoint.PhaseFractions.Span[0]);
            Assert.AreEqual(0.25, secondPoint.PhaseFractions.Span[1]);
            Assert.AreEqual(310.0, secondPoint.Temperature);
        }

        [TestMethod]
        [DataRow(new double[] { 1.0 }, "number of fractions")]
        [DataRow(new double[] { double.NaN, 0.75 }, "between zero and one")]
        [DataRow(new double[] { -0.1, 1.1 }, "between zero and one")]
        [DataRow(new double[] { 0.0, 1.1 }, "between zero and one")]
        [DataRow(new double[] { 0.1, 0.8 }, "sum to one")]
        public void InvalidFractionsLeaveStateUnchanged(double[] fractions, string expectedMessage)
        {
            var state = new TestMetallState(300.0, 0.75, 0.25);

            var exception = Assert.ThrowsException<ArgumentException>(() => state.Update(400.0, fractions));

            StringAssert.Contains(exception.Message, expectedMessage);
            Assert.AreEqual(300.0, state.Temperature);
            Assert.AreEqual(0.75, state.PhaseFractions.Span[0]);
            Assert.AreEqual(0.25, state.PhaseFractions.Span[1]);
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        public void InvalidTemperatureLeavesStateUnchanged(double temperature)
        {
            var state = new TestMetallState(300.0, 0.75, 0.25);
            var fractions = new[] { 0.25, 0.75 };

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => state.Update(temperature, fractions));

            Assert.AreEqual("temperature", exception.ParamName);
            Assert.AreEqual(300.0, state.Temperature);
            Assert.AreEqual(0.75, state.PhaseFractions.Span[0]);
            Assert.AreEqual(0.25, state.PhaseFractions.Span[1]);
        }
    }

    internal sealed class TestMetallState : MetallMaterialState
    {
        public TestMetallState(double temperature, IReadOnlyList<PhaseDefinition> phases)
            : base(temperature, phases)
        {
        }

        public TestMetallState(double temperature, params double[] initialFractions)
            : this(temperature, initialFractions.Select((fraction, index) => new PhaseDefinition($"Phase {index}", fraction)).ToArray())
        {
        }
    }
}
