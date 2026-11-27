using MaterialDB.Core;
using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestMechanicalMaterialState
    {
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void MechanicalStateStoresStrainAndStressTensors(bool elastoplastic)
        {
            var phases = new[] { new PhaseDefinition("Ferrite", 1.0) };
            var state = elastoplastic
                ? new ElastoplasticSolidMaterialState(300.0, phases)
                : new ElasticSolidMaterialState(300.0, phases);

            var zeroStrain = new StrainTensor(0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
            var zeroStress = new StressTensor(0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
            Assert.AreEqual(zeroStrain, state.Strain);
            Assert.AreEqual(zeroStress, state.Stress);
            Assert.AreEqual(zeroStrain, state.ThermalStrain);

            var totalStrain = new StrainTensor(0.01, 0.02, 0.03, 0.04, 0.05, 0.06);
            var stress = new StressTensor(10.0, 20.0, 30.0, 40.0, 50.0, 60.0);
            state.Strain = totalStrain;
            state.Stress = stress;
            state.ThermalStrain = new StrainTensor(0.001, 0.002, 0.003, 0.004, 0.005, 0.006);
            state.Temperature = 400.0;
            var fractions = new[] { 1.0 };
            state.Update(fractions);
            var strain = state.ThermalStrain;

            Assert.AreEqual(400.0, state.Temperature);
            Assert.AreEqual(totalStrain, state.Strain);
            Assert.AreEqual(stress, state.Stress);
            Assert.AreEqual(0.001, strain.XX);
            Assert.AreEqual(0.002, strain.YY);
            Assert.AreEqual(0.003, strain.ZZ);
            Assert.AreEqual(0.004, strain.XY);
            Assert.AreEqual(0.005, strain.XZ);
            Assert.AreEqual(0.006, strain.YZ);
        }

        [TestMethod]
        public void ElastoplasticStateStoresElasticStrainAndPlasticState()
        {
            var phases = new[] { new PhaseDefinition("Ferrite", 1.0) };
            var state = new ElastoplasticSolidMaterialState(300.0, phases);
            var zeroStrain = new StrainTensor(0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
            Assert.AreEqual(zeroStrain, state.ElasticStrain);
            Assert.AreEqual(zeroStrain, state.PlasticCorrection);
            Assert.AreEqual(0.0, state.CumulativePlasticStrain);

            var elasticStrain = new StrainTensor(0.001, 0.002, 0.003, 0.004, 0.005, 0.006);
            var plasticCorrection = new StrainTensor(0.01, -0.02, 0.03, -0.04, 0.05, -0.06);
            state.ElasticStrain = elasticStrain;
            state.PlasticCorrection = plasticCorrection;
            state.CumulativePlasticStrain = 0.02;

            Assert.AreEqual(elasticStrain, state.ElasticStrain);
            Assert.AreEqual(plasticCorrection, state.PlasticCorrection);
            Assert.AreEqual(zeroStrain, state.Strain);
            Assert.AreEqual(0.02, state.CumulativePlasticStrain);
        }
    }
}
