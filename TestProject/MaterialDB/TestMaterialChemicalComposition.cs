using MaterialDB.MaterialData;
using MaterialDB.MaterialProperties;
using MaterialDB.Materials;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestMaterialChemicalComposition
    {
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void FluidMaterialUsesDefaultOrCopiesSuppliedComposition(bool isGas)
        {
            var property = new ConstantProperty<FluidMaterialState>(1.0);
            var source = new Dictionary<ChemElement, float> { [ChemElement.C] = 0.18f };

            FluidMaterial defaultMaterial = isGas
                ? new GasMaterial("Gas", 0.03, property, property, property, property)
                : new LiquidMaterial("Liquid", true, property, property, property, property);
            FluidMaterial configuredMaterial = isGas
                ? new GasMaterial("Gas", 0.03, property, property, property, property, source)
                : new LiquidMaterial("Liquid", true, property, property, property, property, source);
            source[ChemElement.C] = 0.2f;

            var elementCount = Enum.GetValues<ChemElement>().Length - 1;
            Assert.AreEqual(elementCount, defaultMaterial.ChemicalComposition.Count);
            Assert.IsFalse(defaultMaterial.ChemicalComposition.ContainsKey(ChemElement.None));
            foreach (var value in defaultMaterial.ChemicalComposition.Values)
                Assert.AreEqual(0.0f, value);

            Assert.AreEqual(1, configuredMaterial.ChemicalComposition.Count);
            Assert.AreEqual(0.18f, configuredMaterial.ChemicalComposition[ChemElement.C]);
        }

        [TestMethod]
        public void UpdateReplacesCompositionWithAnIndependentCopy()
        {
            var property = new ConstantProperty<FluidMaterialState>(1.0);
            var material = new GasMaterial("Gas", 0.03, property, property, property, property);
            var previous = material.ChemicalComposition;
            var source = new Dictionary<ChemElement, float> { [ChemElement.C] = 0.18f };

            material.UpdateChemicalComposition(source);
            source[ChemElement.C] = 0.2f;

            Assert.AreEqual(1, material.ChemicalComposition.Count);
            Assert.AreEqual(0.18f, material.ChemicalComposition[ChemElement.C]);
            Assert.AreEqual(0.0f, previous[ChemElement.C]);
        }

        [TestMethod]
        [DataRow(-0.1f)]
        [DataRow(float.NaN)]
        [DataRow(float.PositiveInfinity)]
        public void UpdateRejectsInvalidContentBeforeReplacingComposition(float invalidContent)
        {
            var property = new ConstantProperty<FluidMaterialState>(1.0);
            var material = new LiquidMaterial("Liquid", true, property, property, property, property);
            var previous = material.ChemicalComposition;
            var source = new Dictionary<ChemElement, float> { [ChemElement.C] = 0.18f, [ChemElement.Si] = invalidContent };

            var exception = Assert.ThrowsException<ArgumentException>(() => material.UpdateChemicalComposition(source));

            Assert.AreEqual("chemicalComposition", exception.ParamName);
            Assert.AreSame(previous, material.ChemicalComposition);
        }
    }
}
