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
        /// Проверяет температурную зависимость свойства отдельно и в модели пластичности фазы.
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
            var state = new ElastoplasticSolidMaterialState(temperature, phases);

            Assert.AreEqual(expected, yieldStrength.Evaluate(state), 1e-12);
            var plasticity = phase.MechanicalProperties.Plasticity;
            Assert.IsNotNull(plasticity);
            Assert.AreEqual(expected, plasticity.YieldStrength.Evaluate(state), 1e-12);
        }
    }
}
