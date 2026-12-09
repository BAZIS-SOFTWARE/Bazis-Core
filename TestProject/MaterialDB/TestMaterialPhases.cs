using MaterialDB.Core;
using MaterialDB.IO;
using MaterialDB.MaterialData;
using MaterialDB.MaterialData.Settings;
using MaterialDB.MaterialProperties;
using MaterialDB.Materials;
using MaterialDB.Models;
using MaterialDB.State;
using Newtonsoft.Json;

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
            Material untypedMaterial = material;
            var firstPoint = new FluidMaterialState(20.0, material.Phases);
            var secondPoint = new FluidMaterialState(30.0, material.Phases);
            phases[0] = secondPhase;
            var fractions = new[] { 0.5, 0.5 };
            firstPoint.Update(fractions);

            Assert.AreSame(material.Phases, untypedMaterial.Phases);
            Assert.AreSame(firstPhase, material.Phases[0]);
            Assert.AreSame(secondPhase, material.Phases[1]);
            Assert.AreEqual(0.75, firstPhase.InitialFraction);
            Assert.AreEqual(0.5, firstPoint.PhaseFractions.Span[0]);
            Assert.AreEqual(0.75, secondPoint.PhaseFractions.Span[0]);
            Assert.AreEqual(1.0, firstPhase.GetKinematicViscosity(firstPoint));
        }

        [TestMethod]
        [DataRow("constant", false)]
        [DataRow("temperature", false)]
        [DataRow("ideal gas", true)]
        [DataRow("temperature and pressure", true)]
        public void CompressibilityFollowsTheDensityModel(string densityModel, bool expected)
        {
            var constant = new ConstantProperty<FluidMaterialState>(1.0);
            var temperatureTable = new Table1D([20.0, 40.0], [2.0, 4.0]);
            var values = new[,] { { 2.0, 6.0 }, { 4.0, 12.0 } };
            IMaterialProperty<FluidMaterialState> density = densityModel switch
            {
                "constant" => constant,
                "temperature" => new Tabled1DProperty<FluidMaterialState>(temperatureTable),
                "ideal gas" => new IdealGasDensity(0.029),
                "temperature and pressure" => new TemperaturePressureDensity([20.0, 40.0], [1.0, 3.0], values),
                _ => throw new ArgumentOutOfRangeException(nameof(densityModel))
            };
            MaterialPhase phase = new FluidMaterialPhase("phase", density, constant, constant, constant);

            Assert.AreEqual(expected, phase.IsCompressible);
        }

        [TestMethod]
        public void FluidDensityRejectsATableWithAShearRateAxis()
        {
            var constant = new ConstantProperty<FluidMaterialState>(1.0);
            var values = new[,] { { 2.0, 6.0 }, { 4.0, 12.0 } };
            var table = new Tabled2DProperty<FluidMaterialState>([20.0, 40.0], [1.0, 3.0], values, "shear rate", state => state.ShearRate);

            var exception = Assert.ThrowsException<ArgumentException>(() => new FluidMaterialPhase("phase", table, constant, constant, constant));

            Assert.AreEqual("density", exception.ParamName);
        }

        [TestMethod]
        public void LegacyPressureDensityImportsACompressiblePhase()
        {
            var item = new LiquidMaterialItem("fluid");
            var density = item[CategoryEnum.Thermal]["Плотность"];
            density.ArgumentKind = global::MaterialDB.ArgumentKind.TemperaturePressure;
            var table = density.DataTable;
            table.Columns[1].ColumnName = "P=1";
            table.Columns.Add("P=3", typeof(double));
            table.Rows.Add(20.0, 2.0, 6.0);
            table.Rows.Add(40.0, 4.0, 12.0);
            var json = JsonConvert.SerializeObject(item);
            var legacyItem = JsonConvert.DeserializeObject<MaterialDBItem>(json);
            Assert.IsNotNull(legacyItem);

            var importer = new LegacyMaterialImporter();
            var material = importer.Import(legacyItem);

            Assert.IsTrue(material.Phases[0].IsCompressible);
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
        [DataRow(true)]
        [DataRow(false)]
        public void MaterialExposesPhaseTransitionsForBothStateTypes(bool isSolid)
        {
            var temperatures = new[] { 10.0, 30.0 };
            var targetFractions = new[] { 0.5, 0.75 };
            var fractionLevels = new[] { 0.25, 0.4375 };
            var times = new[,] { { 2.0, 4.0 }, { 2.0, 4.0 } };
            var kostinen = new KostinenReaction("target", 0, 1, temperatures, targetFractions);
            var avrami = new AvramiReaction("kinetic", 0, 1, temperatures, fractionLevels, times);
            var transitions = new PhaseReaction[] { kostinen, avrami };

            Material material;
            PhaseMaterialState state;
            if (isSolid)
            {
                var property = new ConstantProperty<PhaseMaterialState>(1.0);
                var orthotropic = new OrthotropicProperty<PhaseMaterialState>(property, property, property);
                var mechanical = new SolidMechanicalProperties(orthotropic, property, orthotropic);
                var source = new SolidMaterialPhase("source", property, property, orthotropic, mechanical, 0.75);
                var product = new SolidMaterialPhase("product", property, property, orthotropic, mechanical, 0.25);
                material = new SolidMaterial("solid", [source, product], phaseTransitions: transitions);
                state = new TermalSolidMaterialState(20.0, material.Phases);
            }
            else
            {
                var property = new ConstantProperty<FluidMaterialState>(1.0);
                var source = new FluidMaterialPhase("source", property, property, property, property, 0.75);
                var product = new FluidMaterialPhase("product", property, property, property, property, 0.25);
                material = new FluidMaterial("fluid", [source, product], phaseTransitions: transitions);
                state = new FluidMaterialState(20.0, material.Phases);
            }

            transitions[0] = avrami;
            var expectedAvramiIncrement = -0.75 * Math.Log(0.75);

            Assert.AreSame(kostinen, material.PhaseTransitions[0]);
            Assert.AreSame(avrami, material.PhaseTransitions[1]);
            Assert.AreEqual(0.375, material.PhaseTransitions[0].EvaluateIncrement(in state, 2.0), 1e-12);
            Assert.AreEqual(expectedAvramiIncrement, material.PhaseTransitions[1].EvaluateIncrement(in state, 2.0), 1e-12);
        }

        [TestMethod]
        [DataRow(2, 0)]
        [DataRow(0, 2)]
        public void MaterialRejectsTransitionsThatReferenceMissingPhases(int sourceIndex, int productIndex)
        {
            var property = new ConstantProperty<FluidMaterialState>(1.0);
            var source = new FluidMaterialPhase("source", property, property, property, property, 0.75);
            var product = new FluidMaterialPhase("product", property, property, property, property, 0.25);
            var transition = new KostinenReaction("target", sourceIndex, productIndex, [10.0, 30.0], [0.5, 0.75]);

            var exception = Assert.ThrowsException<ArgumentException>(() => new FluidMaterial("fluid", [source, product], phaseTransitions: [transition]));

            Assert.AreEqual("phaseTransitions", exception.ParamName);
        }

        [TestMethod]
        public void SolidPhaseUsesItsOwnPropertiesAndYieldStrength()
        {
            var property = new ConstantProperty<PhaseMaterialState>(200.0);
            var orthotropic = new OrthotropicProperty<PhaseMaterialState>(property, property, property);
            var mechanical = new SolidMechanicalProperties(orthotropic, property, orthotropic, property);
            var phase = new SolidMaterialPhase("austenite", property, property, orthotropic, mechanical);
            var phases = new[] { phase };
            var state = new MechanicalSolidMaterialState(20.0, phases);
            var plasticity = new PlasticityModel(mechanical);

            Assert.AreSame(property, phase.Density);
            Assert.AreSame(orthotropic, phase.ThermalConductivity);
            Assert.AreSame(mechanical, phase.MechanicalProperties);
            Assert.AreEqual(PlasticityMode.Ideal, phase.IsPlasticity);
            Assert.AreSame(property, mechanical.YieldStrength);
            Assert.AreEqual(200.0, mechanical.YieldStrength!.Evaluate(state));
            Assert.AreEqual(0.0, plasticity.EvaluateHardening(state));
            Assert.AreEqual(1.0, state.PhaseFractions.Span[0]);
        }

        [TestMethod]
        [DataRow(HardeningLawKind.Linear, 0.001, 100.0, PlasticityMode.Ideal)]
        [DataRow(HardeningLawKind.Exponential, 10.0, 63.212055882855765, PlasticityMode.None)]
        public void PlasticityModelUsesCurrentPhaseProperties(HardeningLawKind law, double coefficientValue, double expectedIncrement, PlasticityMode targetMode)
        {
            var yieldStrength = new ConstantProperty<PhaseMaterialState>(200.0);
            var tensileStrength = new ConstantProperty<PhaseMaterialState>(300.0);
            var coefficient = new ConstantProperty<PhaseMaterialState>(coefficientValue);
            var orthotropic = new OrthotropicProperty<PhaseMaterialState>(yieldStrength, yieldStrength, yieldStrength);
            var mechanical = new SolidMechanicalProperties(orthotropic, yieldStrength, orthotropic);
            var phase = new SolidMaterialPhase("austenite", yieldStrength, yieldStrength, orthotropic, mechanical);
            var state = new MechanicalSolidMaterialState(20.0, new[] { phase }) { CumulativePlasticStrain = 0.1 };
            var model = new PlasticityModel(mechanical);

            Assert.AreEqual(PlasticityMode.None, phase.IsPlasticity);
            Assert.ThrowsException<InvalidOperationException>(() => phase.IsPlasticity = PlasticityMode.Ideal);
            Assert.ThrowsException<InvalidOperationException>(() => phase.IsPlasticity = PlasticityMode.Hardening);
            Assert.ThrowsException<ArgumentException>(() => mechanical.SetPlasticity(yieldStrength, tensileStrength));
            var missingYield = Assert.ThrowsException<ArgumentException>(() => model.HardeningLaw = law);
            StringAssert.Contains(missingYield.Message, nameof(mechanical.YieldStrength));
            mechanical.SetPlasticity(yieldStrength);
            var missingCoefficient = Assert.ThrowsException<ArgumentException>(() => model.HardeningLaw = law);
            StringAssert.Contains(missingCoefficient.Message, nameof(mechanical.HardeningCoefficient));
            Assert.IsNull(model.HardeningLaw);
            Assert.AreEqual(PlasticityMode.Ideal, phase.IsPlasticity);

            mechanical.SetPlasticity(yieldStrength, tensileStrength, coefficient);
            Assert.AreEqual(PlasticityMode.Hardening, phase.IsPlasticity);
            Assert.ThrowsException<InvalidOperationException>(() => model.EvaluateHardening(state));
            model.HardeningLaw = law;
            Assert.AreEqual<HardeningLawKind?>(law, model.HardeningLaw);
            Assert.AreEqual(expectedIncrement, model.EvaluateHardening(state), 1e-12);

            mechanical.SetPlasticity(yieldStrength);
            Assert.ThrowsException<InvalidOperationException>(() => model.EvaluateHardening(state));
            mechanical.SetPlasticity(yieldStrength, tensileStrength, coefficient);

            phase.IsPlasticity = targetMode;
            Assert.AreEqual(targetMode, phase.IsPlasticity);
            var expectedYieldStrength = targetMode == PlasticityMode.Ideal ? yieldStrength : null;
            Assert.AreSame(expectedYieldStrength, mechanical.YieldStrength);
            Assert.IsNull(mechanical.TensileStrength);
            Assert.IsNull(mechanical.HardeningCoefficient);
            Assert.AreEqual<HardeningLawKind?>(law, model.HardeningLaw);
            Assert.ThrowsException<InvalidOperationException>(() => model.EvaluateHardening(state));
            model.HardeningLaw = null;
            Assert.AreEqual(0.0, model.EvaluateHardening(state));
        }

        [TestMethod]
        [DataRow(2, false, false, PlasticityMode.None, null)]
        [DataRow(0, true, true, PlasticityMode.Ideal, null)]
        [DataRow(1, true, false, PlasticityMode.Hardening, HardeningLawKind.Linear)]
        [DataRow(2, true, true, PlasticityMode.Hardening, HardeningLawKind.Exponential)]
        public void LegacySolidPhaseImportsPlasticityModeAndLaw(int legacyLaw, bool hasYieldStrength, bool hasCrystallization, PlasticityMode expectedMode, HardeningLawKind? expectedLaw)
        {
            var settings = new SolidMaterialSettings { HardeningModel = legacyLaw };
            var item = new SolidMaterialItem("steel", settings);
            if (!hasCrystallization)
                item[CategoryEnum.General].PropertyData.Remove("Кристаллизация");

            var properties = item[CategoryEnum.Mechanical];
            if (hasYieldStrength)
                properties["Предел текучести"].DataTable.Rows.Add(20.0, 200.0);
            properties["Предел прочности"].DataTable.Rows.Add(20.0, 300.0);
            properties["Коэффициент упрочнения"].DataTable.Rows.Add(20.0, 10.0);

            var importer = new LegacyMaterialImporter();
            var material = importer.Import(item);
            var phase = material.Phases[0] as SolidMaterialPhase;
            Assert.IsNotNull(phase);
            Assert.AreEqual(expectedMode, phase.IsPlasticity);
            var legacySettings = material as ILegacyHardeningLaw;
            Assert.AreEqual(expectedLaw, legacySettings?.LegacyHardeningLaw);
            if (expectedLaw is not null)
            {
                var model = new PlasticityModel(phase.MechanicalProperties)
                {
                    HardeningLaw = legacySettings?.LegacyHardeningLaw
                };
                Assert.AreEqual(expectedLaw, model.HardeningLaw);
            }
        }

        [TestMethod]
        [DataRow(PlasticityMode.None)]
        [DataRow(PlasticityMode.Ideal)]
        [DataRow(PlasticityMode.Hardening)]
        public void MetalicMaterialRequiresPlasticityForEveryPhase(PlasticityMode productMode)
        {
            var yieldStrength = new ConstantProperty<PhaseMaterialState>(200.0);
            var orthotropic = new OrthotropicProperty<PhaseMaterialState>(yieldStrength, yieldStrength, yieldStrength);
            var sourceProperties = new SolidMechanicalProperties(orthotropic, yieldStrength, orthotropic, yieldStrength);
            var productProperties = new SolidMechanicalProperties(orthotropic, yieldStrength, orthotropic);
            if (productMode == PlasticityMode.Ideal)
                productProperties.SetPlasticity(yieldStrength);
            else if (productMode == PlasticityMode.Hardening)
            {
                var tensileStrength = new ConstantProperty<PhaseMaterialState>(300.0);
                var coefficient = new ConstantProperty<PhaseMaterialState>(0.001);
                productProperties.SetPlasticity(yieldStrength, tensileStrength, coefficient);
            }

            var source = new SolidMaterialPhase("source", yieldStrength, yieldStrength, orthotropic, sourceProperties);
            var product = new SolidMaterialPhase("product", yieldStrength, yieldStrength, orthotropic, productProperties, 0.0);
            var phases = new[] { source, product };
            var solid = new SolidMaterial("solid", phases);
            Assert.AreSame(product, solid.Phases[1]);
            if (productMode == PlasticityMode.None)
            {
                var exception = Assert.ThrowsException<ArgumentException>(() => new MetalicMaterial("steel", phases));
                Assert.AreEqual("phases", exception.ParamName);
                StringAssert.Contains(exception.Message, product.Name);
            }
            else
            {
                var material = new MetalicMaterial("steel", phases);
                Assert.AreSame(product, material.Phases[1]);
            }
        }

        [TestMethod]
        public void LegacyMetalRejectsPhaseWithMissingYieldStrength()
        {
            var item = new SolidMaterialItem("steel");
            item.AddPhase("product", 0.0);
            var yieldStrength = item[CategoryEnum.Mechanical]["Предел текучести"].DataTable;
            yieldStrength.Rows.Add(20.0, 200.0, DBNull.Value);
            var importer = new LegacyMaterialImporter();

            var exception = Assert.ThrowsException<ArgumentException>(() => importer.Import(item));
            Assert.AreEqual("phases", exception.ParamName);
            StringAssert.Contains(exception.Message, "product");
        }

        [TestMethod]
        [DataRow(0.0, 8.0, 30.0, 12.0)]
        [DataRow(0.5, 5.0, 26.0, 7.0)]
        [DataRow(1.0, 2.0, 10.0, 2.0)]
        public void EffectiveFluidPropertiesUseCurrentVolumeFractions(double firstFraction, double expectedDensity, double expectedHeat, double expectedConductivity)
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
            var material = new FluidMaterial("mixture", phases);
            var state = new FluidMaterialState(20.0, material.Phases);
            var fractions = new[] { firstFraction, 1.0 - firstFraction };
            state.Update(fractions);

            Assert.AreEqual(expectedDensity, material.GetDensity(state), 1e-12);
            Assert.AreEqual(expectedHeat, material.GetSpecificHeat(state), 1e-12);
            Assert.AreEqual(expectedConductivity, material.GetThermalConductivity(state), 1e-12);
        }

        /// <summary>
        /// Проверяет эффективные свойства твёрдого материала при изменении температуры и объёмных долей фаз.
        /// </summary>
        [TestMethod]
        [DataRow(110.0, 0.0, 8.0, 30.0, 12.0, 16.0, 20.0)]
        [DataRow(110.0, 0.5, 5.0, 26.0, 7.0, 10.0, 13.0)]
        [DataRow(110.0, 1.0, 2.0, 10.0, 2.0, 4.0, 6.0)]
        [DataRow(20.0, 0.5, 5.0, 25.6, 7.0, 10.0, 13.0)]
        public void EffectiveSolidPropertiesUseTemperatureAndVolumeFractions(double temperature, double firstFraction, double expectedDensity, double expectedHeat, double expectedConductivityX, double expectedConductivityY, double expectedConductivityZ)
        {
            var firstDensity = new ConstantProperty<PhaseMaterialState>(2.0);
            var secondDensity = new ConstantProperty<PhaseMaterialState>(8.0);
            var temperatures = new[] { 20.0, 200.0 };
            var heatValues = new[] { 8.0, 12.0 };
            var heatTable = new Table1D(temperatures, heatValues);
            var firstHeat = new Tabled1DProperty<PhaseMaterialState>(heatTable);
            var secondHeat = new ConstantProperty<PhaseMaterialState>(30.0);

            var firstConductivityX = new ConstantProperty<PhaseMaterialState>(2.0);
            var firstConductivityY = new ConstantProperty<PhaseMaterialState>(4.0);
            var firstConductivityZ = new ConstantProperty<PhaseMaterialState>(6.0);
            var firstConductivity = new OrthotropicProperty<PhaseMaterialState>(firstConductivityX, firstConductivityY, firstConductivityZ);
            var secondConductivityX = new ConstantProperty<PhaseMaterialState>(12.0);
            var secondConductivityY = new ConstantProperty<PhaseMaterialState>(16.0);
            var secondConductivityZ = new ConstantProperty<PhaseMaterialState>(20.0);
            var secondConductivity = new OrthotropicProperty<PhaseMaterialState>(secondConductivityX, secondConductivityY, secondConductivityZ);

            var youngModulus = new ConstantProperty<PhaseMaterialState>(200_000.0);
            var isotropicYoungModulus = new OrthotropicProperty<PhaseMaterialState>(youngModulus, youngModulus, youngModulus);
            var poissonRatio = new ConstantProperty<PhaseMaterialState>(0.3);
            var thermalExpansion = new ConstantProperty<PhaseMaterialState>(1.2e-5);
            var isotropicThermalExpansion = new OrthotropicProperty<PhaseMaterialState>(thermalExpansion, thermalExpansion, thermalExpansion);
            var mechanical = new SolidMechanicalProperties(isotropicYoungModulus, poissonRatio, isotropicThermalExpansion);
            var firstPhase = new SolidMaterialPhase("ferrite", firstDensity, firstHeat, firstConductivity, mechanical, 0.75);
            var secondPhase = new SolidMaterialPhase("austenite", secondDensity, secondHeat, secondConductivity, mechanical, 0.25);
            var phases = new[] { firstPhase, secondPhase };
            var material = new SolidMaterial("steel", phases);
            var state = new TermalSolidMaterialState(temperature, material.Phases);
            var fractions = new[] { firstFraction, 1.0 - firstFraction };
            state.Update(fractions);

            var density = material.GetDensity(state);
            var heat = material.GetSpecificHeat(state);
            var conductivity = material.GetThermalConductivity(state);
            var expectedConductivity = new[] { expectedConductivityX, expectedConductivityY, expectedConductivityZ };

            Assert.AreEqual(expectedDensity, density, 1e-12);
            Assert.AreEqual(expectedHeat, heat, 1e-12);
            CollectionAssert.AreEqual(expectedConductivity, conductivity);
        }

        [TestMethod]
        public void EffectivePropertiesSkipInvalidPropertiesOfAbsentPhases()
        {
            var valid = new ConstantProperty<FluidMaterialState>(2.0);
            var invalid = new ConstantProperty<FluidMaterialState>(-1.0);
            var active = new FluidMaterialPhase("active", valid, valid, valid, valid);
            var absent = new FluidMaterialPhase("absent", invalid, invalid, invalid, invalid, 0.0);
            var phases = new[] { active, absent };
            var material = new FluidMaterial("mixture", phases);
            var state = new FluidMaterialState(20.0, material.Phases);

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
            var state = new FluidMaterialState(20.0, material.Phases);

            Assert.AreEqual(2.0, material.GetThermalConductivity(state));
            Assert.ThrowsException<InvalidOperationException>(() => material.GetDensity(state));
            Assert.ThrowsException<InvalidOperationException>(() => material.GetSpecificHeat(state));
        }
    }
}
