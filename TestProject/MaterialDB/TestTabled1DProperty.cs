using MaterialDB.Core;
using MaterialDB.MaterialProperties;
using MaterialDB.Materials;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestTabled1DProperty
    {
        /// <summary>
        /// Проверяет температурную зависимость предела текучести фазы.
        /// </summary>
        [TestMethod]
        [DataRow(20.0, 300.0)]
        [DataRow(110.0, 210.0)]
        [DataRow(200.0, 120.0)]
        public void TemperatureTableDefinesPhaseYieldStrength(double temperature, double expected)
        {
            var temperatures = new[] { 20.0, 200.0 };
            var strengths = new[] { 300.0, 120.0 };
            var table = new Table1D(temperatures, strengths);
            var yieldStrength = new Tabled1DProperty<PhaseMaterialState>(table);
            var constant = new ConstantProperty<PhaseMaterialState>(1.0);
            var isotropic = new OrthotropicProperty<PhaseMaterialState>(constant, constant, constant);
            var mechanics = new SolidMechanicalProperties(isotropic, constant, isotropic, yieldStrength);
            var phase = new SolidMaterialPhase("austenite", constant, constant, isotropic, mechanics);
            var phases = new[] { phase };
            var state = new MechanicalSolidMaterialState(temperature, phases);

            Assert.AreEqual(expected, yieldStrength.Evaluate(state), 1e-12);
            var phaseYieldStrength = phase.MechanicalProperties.YieldStrength;
            Assert.IsNotNull(phaseYieldStrength);
            Assert.AreEqual(expected, phaseYieldStrength.Evaluate(state), 1e-12);
        }

        [TestMethod]
        [DataRow(100.0, 30.0)]
        [DataRow(0.0, 30.0)]
        public void SetPropertyTableValueUpdatesExistingNode(double temperature, double value)
        {
            var table = new Table1D([0.0, 100.0], [10.0, 20.0]);
            var property = new Tabled1DProperty<FluidMaterialState>(table);
            var node = new FluidMaterialState { Temperature = temperature };
            var midpoint = new FluidMaterialState { Temperature = 50.0 };
            var otherValue = temperature == 0.0 ? 20.0 : 10.0;

            property.SetPropertyTableValue(temperature, value);

            Assert.AreEqual(value, property.GetPropertyTableValue(temperature));
            Assert.AreEqual(value, property.Evaluate(node));
            Assert.AreEqual((value + otherValue) / 2.0, property.Evaluate(midpoint));
        }

        [TestMethod]
        [DataRow(50.0)]
        [DataRow(double.NaN)]
        public void GetPropertyTableValueRejectsCoordinatesOutsideNodes(double temperature)
        {
            var table = new Table1D([0.0, 100.0], [10.0, 20.0]);
            var property = new Tabled1DProperty<FluidMaterialState>(table);

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => property.GetPropertyTableValue(temperature));

            Assert.AreEqual("temperature", exception.ParamName);
        }

        [TestMethod]
        [DataRow(50.0, 30.0, "temperature")]
        [DataRow(100.0, double.NaN, "value")]
        public void InvalidNodeEditKeepsExistingValue(double temperature, double value, string parameter)
        {
            var table = new Table1D([0.0, 100.0], [10.0, 20.0]);
            var property = new Tabled1DProperty<FluidMaterialState>(table);
            var node = new FluidMaterialState { Temperature = 100.0 };

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => property.SetPropertyTableValue(temperature, value));

            Assert.AreEqual(parameter, exception.ParamName);
            Assert.AreEqual(20.0, property.Evaluate(node));
        }
    }
}
