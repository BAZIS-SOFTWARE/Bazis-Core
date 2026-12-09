using MaterialDB.MaterialProperties;
using MaterialDB.Materials;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestCompiledFormulaProperty
    {
        private readonly FormulaPropertyFactory _factory = new();

        [TestMethod]
        [DataRow(false, "T + P", 22.0)]
        [DataRow(true, "T + ShearRate", 25.0)]
        public void SetPropertyFormulaRecompilesWithOriginalArguments(bool allowShearRate, string expression, double expected)
        {
            var property = _factory.CreateFluidProperty("T", allowShearRate);
            var state = new FluidMaterialState { Temperature = 20.0, Pressure = 2.0, ShearRate = 5.0 };

            property.SetPropertyFormula(expression);

            Assert.AreEqual(expression, property.ExpressionText);
            Assert.AreEqual(expected, property.Evaluate(state));
        }

        [TestMethod]
        [DataRow("T + ShearRate")]
        [DataRow("T +")]
        [DataRow("T = 10")]
        public void InvalidFormulaEditKeepsExistingExpressionAndEvaluation(string expression)
        {
            var property = _factory.CreateFluidProperty("T + P");
            var state = new FluidMaterialState { Temperature = 20.0, Pressure = 2.0, ShearRate = 5.0 };

            var exception = Assert.ThrowsException<ArgumentException>(() => property.SetPropertyFormula(expression));

            Assert.AreEqual("expression", exception.ParamName);
            Assert.AreEqual("T + P", property.ExpressionText);
            Assert.AreEqual(22.0, property.Evaluate(state));
        }

        [TestMethod]
        [DataRow("0.5 * Math.Pow(T, 2) + 1", 9.0, 19.0)]
        [DataRow("1 / 2 + T", 4.5, 6.5)]
        [DataRow("-(T - 2) % 3", -2.0, -1.0)]
        [DataRow("Math.Sqrt(T - 2) + 1e-2", 1.4242135623730952, 2.01)]
        [DataRow("Math.Cos(Math.PI) + T", 3.0, 5.0)]
        [DataRow("3", 3.0, 3.0)]
        public void FluidTemperatureFormulaUsesCurrentState(string expression, double initial, double updated)
        {
            var property = _factory.CreateFluidProperty(expression);
            var state = new FluidMaterialState { Temperature = 4.0 };

            Assert.AreEqual(expression, property.ExpressionText);
            Assert.AreEqual(initial, property.Evaluate(state), 1e-12);
            state.Temperature = 6.0;
            Assert.AreEqual(updated, property.Evaluate(state), 1e-12);
        }

        [TestMethod]
        [DataRow(20.0, 0.2)]
        [DataRow(80.0, 0.35)]
        public void FluidFormulaUsesStatePressureAndTemperature(double temperature, double pressure)
        {
            var formula = _factory.CreateFluidProperty("P / (T + 273.15)");
            var constant = new ConstantProperty<FluidMaterialState>(1.0);
            var phase = new FluidMaterialPhase("gas", formula, constant, constant, constant);
            var phases = new[] { phase };
            var gas = new FluidMaterial("Test gas", phases);
            var state = new FluidMaterialState { Temperature = temperature, Pressure = pressure };

            Assert.AreSame(phase, gas.Phases[0]);
            Assert.AreSame(formula, phase.Density);
            Assert.AreEqual(pressure / (temperature + 273.15), phase.Density.Evaluate(state), 1e-12);
        }

        [TestMethod]
        [DataRow(0.0, 2.0)]
        [DataRow(5.0, 4.5)]
        public void LiquidViscosityFormulaUsesShearRate(double shearRate, double expected)
        {
            var property = _factory.CreateFluidProperty("0.1 * T + 0.5 * ShearRate", allowShearRate: true);
            var state = new FluidMaterialState { Temperature = 20.0, ShearRate = shearRate };

            Assert.AreEqual(expected, property.Evaluate(state), 1e-12);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        [DataRow(-1.0)]
        public void FormulaRequiresValidShearRateOnlyWhenUsed(double? shearRate)
        {
            var dependent = _factory.CreateFluidProperty("0.1 * T + ShearRate", allowShearRate: true);
            var independent = _factory.CreateFluidProperty("0.1 * T", allowShearRate: true);
            var state = new FluidMaterialState { Temperature = 20.0, Pressure = double.NaN, ShearRate = shearRate };

            var exception = Assert.ThrowsException<ArgumentException>(() => dependent.Evaluate(state));
            StringAssert.Contains(exception.Message, "ShearRate");
            Assert.AreEqual(2.0, independent.Evaluate(state), 1e-12);
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        public void FormulaRejectsNonFinitePressureWhenUsed(double pressure)
        {
            var property = _factory.CreateFluidProperty("P + T");
            var state = new FluidMaterialState { Temperature = 20.0, Pressure = pressure };

            var exception = Assert.ThrowsException<ArgumentException>(() => property.Evaluate(state));
            StringAssert.Contains(exception.Message, "'P'");
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("Math.Pow(T, )")]
        [DataRow("T + Z")]
        [DataRow("T + t")]
        [DataRow("T = 10")]
        [DataRow("T > 0 ? T : 0")]
        [DataRow("Math.IEEERemainder(T, 2)")]
        [DataRow("T.GetHashCode()")]
        public void InvalidFluidFormulaIsRejectedDuringConstruction(string expression)
        {
            var exception = Assert.ThrowsException<ArgumentException>(() => _factory.CreateFluidProperty(expression));
            Assert.AreEqual("expression", exception.ParamName);
        }

        [TestMethod]
        public void FluidFormulaRejectsShearRateUnlessEnabled()
        {
            var exception = Assert.ThrowsException<ArgumentException>(() => _factory.CreateFluidProperty("T + ShearRate"));
            StringAssert.Contains(exception.Message, "ShearRate");
        }

        [TestMethod]
        [DataRow("T / 0")]
        [DataRow("Math.Sqrt(-T)")]
        [DataRow("Math.Exp(1000 * T)")]
        public void FormulaRejectsNonFiniteResultDuringEvaluation(string expression)
        {
            var property = _factory.CreateFluidProperty(expression);
            var state = new FluidMaterialState { Temperature = 1.0 };

            var exception = Assert.ThrowsException<ArithmeticException>(() => property.Evaluate(state));
            StringAssert.Contains(exception.Message, expression);
        }
    }
}
