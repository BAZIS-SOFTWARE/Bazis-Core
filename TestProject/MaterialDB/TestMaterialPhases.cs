using MaterialDB.MaterialProperties;
using MaterialDB.Materials;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestMaterialPhases
    {
        [TestMethod]
        public void MaterialAndPointsOwnIndependentPhaseCollections()
        {
            var property = new ConstantProperty<FluidMaterialState>(2.0);
            var firstPhase = new FluidMaterialPhase("liquid", property, property, property, property, 0.75);
            var secondPhase = new FluidMaterialPhase("vapor", property, property, property, property, 0.25);
            var phases = new[] { firstPhase, secondPhase };
            var material = new FluidMaterial("mixture", phases);
            var firstPoint = new TestFluidState(20.0, material.Phases);
            var secondPoint = new TestFluidState(30.0, material.Phases);
            phases[0] = secondPhase;
            var fractions = new[] { 0.5, 0.5 };
            firstPoint.Update(fractions);

            Assert.AreSame(firstPhase, material.Phases[0]);
            Assert.AreEqual(FractionBasis.Volume, material.FractionBasis);
            Assert.AreSame(secondPhase, material.Phases[1]);
            Assert.AreEqual(0.75, firstPhase.InitialFraction);
            Assert.AreEqual(0.5, firstPoint.PhaseFractions.Span[0]);
            Assert.AreEqual(0.75, secondPoint.PhaseFractions.Span[0]);
            Assert.AreEqual(1.0, firstPhase.GetKinematicViscosity(firstPoint));
        }

        [TestMethod]
        [DataRow("first", 0.25, 2)]
        [DataRow("second", 0.5, 2)]
        [DataRow("second", 0.25, 0)]
        public void MaterialRejectsInvalidPhaseCollections(string secondName, double secondFraction, int phaseCount)
        {
            var property = new ConstantProperty<FluidMaterialState>(1.0);
            var firstPhase = new FluidMaterialPhase("first", property, property, property, property, 0.75);
            var secondPhase = new FluidMaterialPhase(secondName, property, property, property, property, secondFraction);
            var phases = new[] { firstPhase, secondPhase };
            Array.Resize(ref phases, phaseCount);

            var exception = Assert.ThrowsException<ArgumentException>(() => new FluidMaterial("mixture", phases));

            Assert.AreEqual("phases", exception.ParamName);
        }

        [TestMethod]
        public void SolidPhaseUsesItsOwnPropertiesAndYieldStrength()
        {
            var property = new ConstantProperty<PhaseMaterialState>(200.0);
            var orthotropic = new OrthotropicProperty<PhaseMaterialState>(property, property, property);
            var mechanical = new SolidMechanicalProperties(orthotropic, property, orthotropic, property);
            var phase = new SolidMaterialPhase("austenite", property, property, orthotropic, mechanical);
            var phases = new[] { phase };
            var state = new ElastoplasticSolidMaterialState(20.0, phases);

            Assert.AreSame(property, phase.Density);
            Assert.AreSame(orthotropic, phase.ThermalConductivity);
            Assert.AreSame(mechanical, phase.MechanicalProperties);
            Assert.IsNotNull(mechanical.Plasticity);
            Assert.AreSame(property, mechanical.Plasticity.YieldStrength);
            Assert.AreEqual(200.0, mechanical.Plasticity.YieldStrength.Evaluate(state));
            Assert.AreEqual(0.0, mechanical.Plasticity.EvaluateHardening(state));
            Assert.AreEqual(1.0, state.PhaseFractions.Span[0]);
        }

        [TestMethod]
        [DataRow(FractionBasis.Mass, 0.0, 8.0, 30.0, 12.0)]
        [DataRow(FractionBasis.Mass, 0.5, 3.2, 20.0, 4.0)]
        [DataRow(FractionBasis.Mass, 1.0, 2.0, 10.0, 2.0)]
        [DataRow(FractionBasis.Volume, 0.0, 8.0, 30.0, 12.0)]
        [DataRow(FractionBasis.Volume, 0.5, 5.0, 26.0, 7.0)]
        [DataRow(FractionBasis.Volume, 1.0, 2.0, 10.0, 2.0)]
        public void EffectiveFluidPropertiesUseCurrentMassAndVolumeFractions(FractionBasis fractionBasis, double firstFraction, double expectedDensity, double expectedHeat, double expectedConductivity)
        {
            var firstDensity = new ConstantProperty<FluidMaterialState>(2.0);
            var secondDensity = new ConstantProperty<FluidMaterialState>(8.0);
            var firstHeat = new ConstantProperty<FluidMaterialState>(10.0);
            var secondHeat = new ConstantProperty<FluidMaterialState>(30.0);
            var firstConductivity = new ConstantProperty<FluidMaterialState>(2.0);
            var secondConductivity = new ConstantProperty<FluidMaterialState>(12.0);
            var firstPhase = new FluidMaterialPhase("first", firstDensity, firstHeat, firstConductivity, firstDensity, 0.75);
            var secondPhase = new FluidMaterialPhase("second", secondDensity, secondHeat, secondConductivity, secondDensity, 0.25);
            var phases = new[] { firstPhase, secondPhase };
            var material = new FluidMaterial("mixture", phases, fractionBasis: fractionBasis);
            var state = new TestFluidState(20.0, material.Phases);
            var fractions = new[] { firstFraction, 1.0 - firstFraction };
            state.Update(fractions);

            Assert.AreEqual(expectedDensity, material.GetDensity(state), 1e-12);
            Assert.AreEqual(expectedHeat, material.GetSpecificHeat(state), 1e-12);
            Assert.AreEqual(expectedConductivity, material.GetThermalConductivity(state), 1e-12);
        }

        [TestMethod]
        [DataRow(FractionBasis.Volume)]
        [DataRow(FractionBasis.Mass)]
        public void EffectivePropertiesSkipInvalidPropertiesOfAbsentPhases(FractionBasis fractionBasis)
        {
            var valid = new ConstantProperty<FluidMaterialState>(2.0);
            var invalid = new ConstantProperty<FluidMaterialState>(-1.0);
            var active = new FluidMaterialPhase("active", valid, valid, valid, valid);
            var absent = new FluidMaterialPhase("absent", invalid, invalid, invalid, invalid, 0.0);
            var phases = new[] { active, absent };
            var material = new FluidMaterial("mixture", phases, fractionBasis: fractionBasis);
            var state = new TestFluidState(20.0, material.Phases);

            Assert.AreEqual(2.0, material.GetDensity(state));
            Assert.AreEqual(2.0, material.GetSpecificHeat(state));
            Assert.AreEqual(2.0, material.GetThermalConductivity(state));

            var fractions = new[] { 0.0, 1.0 };
            state.Update(fractions);
            Assert.ThrowsException<InvalidOperationException>(() => material.GetDensity(state));
            Assert.ThrowsException<InvalidOperationException>(() => material.GetSpecificHeat(state));
            Assert.ThrowsException<InvalidOperationException>(() => material.GetThermalConductivity(state));
        }

        [TestMethod]
        public void VolumeWeightedConductivityDoesNotRequirePhaseDensity()
        {
            var density = new ConstantProperty<FluidMaterialState>(-1.0);
            var property = new ConstantProperty<FluidMaterialState>(2.0);
            var phase = new FluidMaterialPhase("phase", density, property, property, property);
            var phases = new[] { phase };
            var material = new FluidMaterial("liquid", phases);
            var state = new TestFluidState(20.0, material.Phases);

            Assert.AreEqual(2.0, material.GetThermalConductivity(state));
            Assert.ThrowsException<InvalidOperationException>(() => material.GetDensity(state));
            Assert.ThrowsException<InvalidOperationException>(() => material.GetSpecificHeat(state));
        }

        [TestMethod]
        [DataRow(-1)]
        [DataRow(2)]
        public void FluidMaterialRejectsUnknownFractionBasis(int basis)
        {
            var property = new ConstantProperty<FluidMaterialState>(1.0);
            var phase = new FluidMaterialPhase("phase", property, property, property, property);
            var phases = new[] { phase };

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => new FluidMaterial("liquid", phases, fractionBasis: (FractionBasis)basis));

            Assert.AreEqual("fractionBasis", exception.ParamName);
        }

        private sealed class TestFluidState : FluidMaterialState
        {
            /// <summary>
            /// Создаёт расчётную точку с начальным составом материала.
            /// </summary>
            public TestFluidState(double temperature, IReadOnlyList<MaterialPhase> phases) : base(temperature, phases)
            {
            }
        }
    }
}
