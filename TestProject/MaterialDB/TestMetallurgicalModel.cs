using MaterialDB.Models;
using MaterialDB.State;
using Newtonsoft.Json;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public sealed class TestMetallurgicalModel
    {
        private const double LegacyPhaseTolerance = 0.15;

        [TestMethod]
        [DataRow(0.0, 100.0, 1, 0.24)]
        [DataRow(0.0, 100.0, 2, 0.21)]
        [DataRow(0.0, 100.0, 4, 0.1975)]
        [DataRow(100.0, 0.0, 1, 0.08)]
        [DataRow(40.0, 40.0, 4, 0.4)]
        [DataRow(0.0, 10.0, 4, 0.0)]
        public void IntegratesOnlyInsideTheReactionTemperatureRange(double startTemperature, double endTemperature, int stepCount, double expectedIncrement)
        {
            var initialState = new PhaseState(123.0, [0.8, 0.1, 0.1]);
            var reaction = new TemperatureRateReaction(0, 1, [20.0, 60.0]);
            var model = new MetallurgicalModel();

            var result = model.Calc(initialState, startTemperature, endTemperature, 10.0, stepCount, [reaction]);

            var fractions = result.PhaseFractions.Span;
            Assert.AreEqual(endTemperature, result.Temperature);
            Assert.AreEqual(0.8 - expectedIncrement, fractions[0], 1e-12);
            Assert.AreEqual(0.1 + expectedIncrement, fractions[1], 1e-12);
            Assert.AreEqual(0.1, fractions[2]);
            Assert.AreEqual(123.0, initialState.Temperature);
            CollectionAssert.AreEqual(new[] { 0.8, 0.1, 0.1 }, initialState.PhaseFractions.ToArray());
        }

        [TestMethod]
        [DataRow(1, 2)]
        [DataRow(2, 1)]
        public void TransfersOnlyTheAvailableFractionInReactionOrder(int firstProduct, int secondProduct)
        {
            var initialState = new PhaseState(40.0, [0.4, 0.3, 0.3]);
            var first = new KostinenReaction("first", 0, firstProduct, [20.0, 60.0], [0.8, 0.8]);
            var second = new KostinenReaction("second", 0, secondProduct, [20.0, 60.0], [0.8, 0.8]);
            var reverse = new KostinenReaction("negative potential", secondProduct, firstProduct, [20.0, 60.0], [0.0, 0.0]);
            var model = new MetallurgicalModel();

            var result = model.Calc(initialState, 40.0, 40.0, 1.0, 2, [first, second, reverse]);

            var fractions = result.PhaseFractions.Span;
            Assert.AreEqual(0.0, fractions[0]);
            Assert.AreEqual(0.7, fractions[firstProduct], 1e-12);
            Assert.AreEqual(0.3, fractions[secondProduct]);
            Assert.AreEqual(1.0, fractions[0] + fractions[1] + fractions[2], 1e-12);
        }

        [TestMethod]
        public void AvramiStartsFromZeroProductWithoutCreatingExtraVolume()
        {
            var startLevel = 1.0 - Math.Exp(-0.125);
            var endLevel = 1.0 - Math.Exp(-0.5);
            var initialState = new PhaseState(40.0, [1.0, 0.0]);
            var reaction = new AvramiReaction("kinetic", 0, 1, [20.0, 60.0], [startLevel, endLevel], new[,] { { 2.0, 4.0 }, { 2.0, 4.0 } });
            var model = new MetallurgicalModel();
            var expectedProduct = startLevel + (1.0 - startLevel) * 0.0625;

            var result = model.Calc(initialState, 40.0, 40.0, 0.5, 1, [reaction]);

            var fractions = result.PhaseFractions.Span;
            Assert.AreEqual(expectedProduct, fractions[1], 1e-12);
            Assert.AreEqual(1.0 - expectedProduct, fractions[0], 1e-12);
            Assert.AreEqual(0.0, initialState.PhaseFractions.Span[1]);
        }

        [TestMethod]
        [DataRow(true, 0.0)]
        [DataRow(false, 2.0)]
        public void ReturnsAnIndependentStateWithoutPhaseTransfer(bool hasReaction, double duration)
        {
            var initialState = new PhaseState(20.0, [1.0, 0.0]);
            var reaction = new KostinenReaction("target", 0, 1, [20.0, 60.0], [0.8, 0.8]);
            IReadOnlyList<PhaseReaction> reactions = hasReaction ? [reaction] : [];
            var model = new MetallurgicalModel();

            var result = model.Calc(initialState, 20.0, 40.0, duration, 4, reactions);

            Assert.AreEqual(typeof(PhaseMaterialState), result.GetType());
            Assert.AreEqual(40.0, result.Temperature);
            CollectionAssert.AreEqual(initialState.PhaseFractions.ToArray(), result.PhaseFractions.ToArray());
            result.Update([0.5, 0.5]);
            Assert.AreEqual(0.0, initialState.PhaseFractions.Span[1]);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void RejectsNonpositiveStepCount(int stepCount)
        {
            var initialState = new PhaseState(20.0, [1.0, 0.0]);
            var model = new MetallurgicalModel();

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => model.Calc(initialState, 20.0, 40.0, 1.0, stepCount, []));

            Assert.AreEqual("stepCount", exception.ParamName);
        }

        [TestMethod]
        public void RejectsReactionsReferencingMissingPhases()
        {
            var initialState = new PhaseState(20.0, [1.0, 0.0]);
            var reaction = new TemperatureRateReaction(0, 2, [40.0, 60.0]);
            var model = new MetallurgicalModel();

            var exception = Assert.ThrowsException<ArgumentException>(() => model.Calc(initialState, 20.0, 30.0, 1.0, 1, [reaction]));

            Assert.AreEqual("reactions", exception.ParamName);
        }

        [TestMethod]
        [DataRow(new double[] { 20.0, 200.0, 400.0, 1000.0 })]
        [DataRow(new double[] { -20.0, 0.0, 10.0, 100.0 })]
        [DataRow(new double[] { -0.01, 0.0, 0.01, 0.75 })]
        [DataRow(new double[] { 0.0, 10.0, 20.0, 100.0 })]
        public void ReactionBoundariesMatchTheTemperatureAxis(double[] temperatures)
        {
            var targets = new double[temperatures.Length];
            var reaction = new KostinenReaction("Охлаждение Аустенит-Мартенсит", 0, 1, temperatures, targets);

            Assert.AreEqual(temperatures[0], reaction.MinimumTemperature);
            Assert.AreEqual(temperatures[^1], reaction.MaximumTemperature);
        }

        [TestMethod]
        [DataRow("Сталь_20ХМ", 0.0, 820.0)]
        [DataRow("Сталь_16ГС", 0.0, 780.0)]
        public void CoolingReactionsHaveExpectedTemperatureBounds(string materialName, double minimum, double maximum)
        {
            var material = LoadLegacyMaterial(materialName);
            var reactions = material.CreateReactions("Охлаждение").ToArray();

            Assert.AreEqual(minimum, reactions.Min(reaction => reaction.MinimumTemperature));
            Assert.AreEqual(maximum, reactions.Max(reaction => reaction.MaximumTemperature));
        }

        [TestMethod]
        [DataRow("Титан_Вт6")]
        [DataRow("Титан_Фиктивный")]
        public void RejectsLegacyTitaniumCoolingTargetsOutsideFractionRange(string materialName)
        {
            var material = LoadLegacyMaterial(materialName);
            var tables = material.Reactions.Where(reaction => reaction.Name.StartsWith("Охлаждение ", StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(300.0, tables.Min(reaction => reaction.Rows[0][0]));
            Assert.AreEqual(980.0, tables.Max(reaction => reaction.Rows[^1][0]));

            var exception = Assert.ThrowsException<ArgumentException>(() => material.CreateReactions("Охлаждение").ToArray());

            Assert.AreEqual("targetFractions", exception.ParamName);
        }

        [TestMethod]
        [DataRow(19.0, 0.0)]
        [DataRow(20.0, 1.0)]
        [DataRow(300.0, 1.0)]
        [DataRow(450.0, 0.75)]
        [DataRow(2000.0, 0.0)]
        public void KostinenReactionUsesTabulatedFraction(double temperature, double expectedMartensite)
        {
            var reaction = new KostinenReaction("Охлаждение Аустенит-Мартенсит", 0, 1, [20.0, 300.0, 600.0, 1500.0], [1.0, 1.0, 0.5, 0.0]);
            var initial = new PhaseState(temperature, [1.0, 0.0]);
            var model = new MetallurgicalModel();

            var state = model.Calc(initial, temperature, temperature, 1.0, 1, [reaction]);

            Assert.AreEqual(expectedMartensite, state.PhaseFractions.Span[1], 0.01);
            AssertPhaseBalance(state);
        }

        [TestMethod]
        [DataRow(38.22, 0.05, 0.95, 0.0, true)]
        [DataRow(8.25, 0.1, 0.4, 0.49, false)]
        [DataRow(1.375, 0.06, 0.0, 0.5, false)]
        [DataRow(0.46, 0.0, 0.05, 0.5, false)]
        [DataRow(0.01, 0.0, 0.05, 0.5, false)]
        public void Steel20KhMCoolsAtFixedRate(double coolingRate, double legacyBainite, double legacyMartensite, double legacyFerrite, bool matchesLegacyFractions)
        {
            var material = LoadLegacyMaterial("Сталь_20ХМ");
            var reactions = material.CreateReactions("Охлаждение").ToArray();
            var initial = material.CreateState(920.0, ["Аустенит"], [1.0]);

            var state = RunLegacyRamp(initial, 20.0, -coolingRate, reactions);

            var fractions = state.PhaseFractions.Span;
            var bainite = fractions[Array.IndexOf(material.Phases, "Бейнит")];
            var martensite = fractions[Array.IndexOf(material.Phases, "Мартенсит")];
            var ferrite = fractions[Array.IndexOf(material.Phases, "Феррит")];
            Assert.AreEqual(0.0, fractions[Array.IndexOf(material.Phases, "Аустенит")], LegacyPhaseTolerance);
            if (matchesLegacyFractions)
            {
                Assert.AreEqual(legacyBainite, bainite, LegacyPhaseTolerance);
                Assert.AreEqual(legacyMartensite, martensite, LegacyPhaseTolerance);
                Assert.AreEqual(legacyFerrite, ferrite, LegacyPhaseTolerance);
                return;
            }

            // В старом расчёте верхний табличный уровень Аврами ограничивал долю продукта.
            var ferriteReaction = material.Reactions.Single(reaction => reaction.Name == "Охлаждение Аустенит-Феррит");
            var legacyProductLimit = ferriteReaction.FractionLevels[^1];
            Assert.IsTrue(ferrite > legacyProductLimit, $"Ferrite fraction {ferrite:G6}, legacy limit {legacyProductLimit:G6}.");
            Assert.IsTrue(ferrite > legacyFerrite + LegacyPhaseTolerance,
                $"Fractions at {coolingRate:G6} degrees/s: bainite {bainite:G6}, martensite {martensite:G6}, ferrite {ferrite:G6}.");
        }

        [TestMethod]
        [DataRow(38.22)]
        [DataRow(8.25)]
        [DataRow(1.375)]
        [DataRow(0.46)]
        public void Steel16GsLosesAusteniteWhenCooling(double coolingRate)
        {
            var material = LoadLegacyMaterial("Сталь_16ГС");
            var reactions = material.CreateReactions("Охлаждение").ToArray();
            var initial = material.CreateState(920.0, ["Аустенит"], [1.0]);

            var state = RunLegacyRamp(initial, 20.0, -coolingRate, reactions);

            var austenite = state.PhaseFractions.Span[Array.IndexOf(material.Phases, "Аустенит")];
            Assert.IsTrue(austenite <= 0.1, $"Residual austenite fraction {austenite:G6}.");
        }

        [TestMethod]
        [DataRow("Сталь_16ГС", 38.22)]
        [DataRow("Сталь_20ХМ", 38.22)]
        [DataRow("Сталь_20ХМ_св", 0.01)]
        [DataRow("Сталь_20ХМ", 0.46)]
        [DataRow("Сталь_16ГС", 8.25)]
        [DataRow("Сталь_16ГС", 1.375)]
        [DataRow("Сталь_16ГС", 0.46)]
        public void HeatingSteelWithMultipleReactionsProducesAustenite(string materialName, double heatingRate)
        {
            var material = LoadLegacyMaterial(materialName);
            var reactions = material.CreateReactions("Нагрев", "Охлаждение").ToArray();
            var initial = new PhaseState(20.0, material.InitialFractions);

            var state = RunLegacyRamp(initial, 1500.0, heatingRate, reactions);

            var austenite = state.PhaseFractions.Span[Array.IndexOf(material.Phases, "Аустенит")];
            Assert.IsTrue(austenite >= 0.1, $"Austenite fraction {austenite:G6}.");
        }

        [TestMethod]
        [DataRow("Сталь_20ХМ", 920.0, 20.0, -127.0, new string[] { "Аустенит" }, new double[] { 1.0 }, "Мартенсит")]
        [DataRow("Сталь_20ХМ", 20.0, 1500.0, 100.0, new string[] { "Бейнит" }, new double[] { 1.0 }, "Аустенит")]
        [DataRow("Титан_Вт6", 30.0, 1650.0, 100.0, new string[] { "альфаБета2" }, new double[] { 1.0 }, "Бета0")]
        [DataRow("Титан_Фиктивный", 30.0, 1650.0, 100.0, new string[] { "альфаАльфа2Бета2", "Фиктивная" }, new double[] { 0.5, 0.5 }, "Бета0")]
        [DataRow("Сталь_30ХГСА", 20.0, 1500.0, 25.0, new string[] { "Бейнит", "Перлит" }, new double[] { 0.5, 0.5 }, "Аустенит")]
        [DataRow("Сталь_30ХГСА", 920.0, 20.0, -150.0, new string[] { "Аустенит" }, new double[] { 1.0 }, "Мартенсит")]
        public void FixedRateHeatingAndCoolingProducesTheExpectedPhase(string materialName, double start, double end, double rate, string[] initialPhases, double[] initialFractions, string expectedPhase)
        {
            var material = LoadLegacyMaterial(materialName);
            var direction = rate < 0.0 ? "Охлаждение" : "Нагрев";
            var reactions = material.CreateReactions(direction).ToArray();
            var initial = material.CreateState(start, initialPhases, initialFractions);

            var state = RunLegacyRamp(initial, end, rate, reactions);

            var fraction = state.PhaseFractions.Span[Array.IndexOf(material.Phases, expectedPhase)];
            Assert.AreEqual(1.0, fraction, LegacyPhaseTolerance, expectedPhase);
        }

        [TestMethod]
        [DataRow("Сталь_20ХМ", new double[] { 20, 300, 500, 900, 1500, 3000, 3000 }, 1.0, 1.0)]
        [DataRow("Сталь_20ХМ_св", new double[] { 20, 300, 500, 900, 1500, 3000, 3000, 2000, 1000, 800, 600, 400, 200, 20 }, 1.0, 0.0)]
        [DataRow("Сталь_20ХМ", new double[] { 20, 300, 500, 900, 1500, 3000, 1500, 800, 500, 300, 150, 20 }, 0.5, 0.0)]
        [DataRow("Сталь_20ХМ", new double[] { 800, 820, 821, 822, 850, 900, 900 }, 0.5, 1.0)]
        [DataRow("X20Cr13", new double[] { 20, 500, 821, 822, 850, 900, 900 }, 0.5, 1.0)]
        public void ThermalCyclePreservesPhaseBalanceAndFinalAustenite(string materialName, double[] temperatures, double duration, double expectedAustenite)
        {
            var material = LoadLegacyMaterial(materialName);
            var reactions = material.CreateReactions("Охлаждение", "Нагрев").ToArray();
            var initial = new PhaseState(temperatures[0], material.InitialFractions);

            var state = RunLegacyCycle(initial, temperatures, duration, reactions);

            var fraction = state.PhaseFractions.Span[Array.IndexOf(material.Phases, "Аустенит")];
            Assert.AreEqual(expectedAustenite, fraction, 0.1);
        }

        [TestMethod]
        public void ShortHeatingCycleUsesOnlyTimeInReactionRange()
        {
            var material = LoadLegacyMaterial("Сталь_20ХМ");
            var reactions = material.CreateReactions("Охлаждение", "Нагрев").ToArray();
            var temperatures = new[] { 20.0, 300.0, 500.0, 900.0, 1500.0, 3000.0, 3000.0 };
            const double duration = 0.75;
            var initial = new PhaseState(temperatures[0], material.InitialFractions);
            var state = RunLegacyCycle(initial, temperatures, duration, reactions);
            var model = new MetallurgicalModel();

            var reactionStart = 730.0;
            var activeDuration = duration * (900.0 - reactionStart) / (900.0 - 500.0);
            var activeState = model.Calc(initial, reactionStart, 900.0, activeDuration, 1, reactions);
            var activeEnd = model.Calc(activeState, 900.0, 1500.0, duration, 1, reactions);
            var austenite = Array.IndexOf(material.Phases, "Аустенит");
            var fraction = state.PhaseFractions.Span[austenite];
            Assert.AreEqual(activeEnd.PhaseFractions.Span[austenite], fraction, 1e-12);
            Assert.IsTrue(fraction < 0.9, $"Austenite fraction {fraction:G6} falls outside the legacy expectation of 1 ± 0.1.");
        }

        [TestMethod]
        public void RejectsRepeatedLegacyTemperatureNodes()
        {
            var exception = Assert.ThrowsException<ArgumentException>(() =>
                new KostinenReaction("Охлаждение Аустенит-Мартенсит", 0, 1, [0.0, 0.0], [0.0, 1.0]));

            Assert.AreEqual("temperatures", exception.ParamName);
        }

        [TestMethod]
        public void RejectsLegacyInitialFractionsOverOne()
        {
            var fractions = new[] { 0.9992, 0.01024, 0.01043, 0.01011, 0.01 };

            var exception = Assert.ThrowsException<ArgumentException>(() => new PhaseState(20.0, fractions));

            Assert.AreEqual("phaseFractions", exception.ParamName);
        }

        /// <summary>
        /// Загружает исходные таблицы превращений и порядок фаз для тестового материала.
        /// </summary>
        private LegacyMaterial LoadLegacyMaterial(string name)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "MaterialDB", "Data", "MetallurgicalReactions.json");
            var json = File.ReadAllText(path);
            var materials = JsonConvert.DeserializeObject<LegacyMaterial[]>(json);
            Assert.IsNotNull(materials);
            return materials.Single(material => material.Name == name);
        }

        /// <summary>
        /// Выполняет нагрев или охлаждение с шагом до одной секунды и заданной скоростью.
        /// </summary>
        private PhaseMaterialState RunLegacyRamp(PhaseMaterialState state, double finalTemperature, double rate, IReadOnlyList<PhaseReaction> reactions)
        {
            var model = new MetallurgicalModel();
            while (state.Temperature != finalTemperature)
            {
                var start = state.Temperature;
                var next = Math.Abs(finalTemperature - start) <= Math.Abs(rate) ? finalTemperature : start + rate;
                var duration = Math.Abs((next - start) / rate);
                state = model.Calc(state, start, next, duration, 1, reactions);
                AssertPhaseBalance(state);
            }

            return state;
        }

        /// <summary>
        /// Проводит расчёт по узловым температурам цикла с постоянным шагом времени.
        /// </summary>
        private PhaseMaterialState RunLegacyCycle(PhaseMaterialState state, double[] temperatures, double duration, IReadOnlyList<PhaseReaction> reactions)
        {
            var model = new MetallurgicalModel();
            for (var i = 1; i < temperatures.Length; i++)
            {
                state = model.Calc(state, temperatures[i - 1], temperatures[i], duration, 1, reactions);
                AssertPhaseBalance(state);
            }

            return state;
        }

        /// <summary>
        /// Проверяет диапазон долей фаз и сохранение их суммы.
        /// </summary>
        private void AssertPhaseBalance(PhaseMaterialState state)
        {
            var total = 0.0;
            foreach (var fraction in state.PhaseFractions.Span)
            {
                Assert.IsTrue(fraction >= 0.0 && fraction <= 1.0);
                total += fraction;
            }

            Assert.AreEqual(1.0, total, 1e-10);
        }

        private sealed class LegacyMaterial
        {
            public required string Name { get; init; }
            public required string[] Phases { get; init; }
            public required double[] InitialFractions { get; init; }
            public required LegacyReaction[] Reactions { get; init; }

            /// <summary>
            /// Сопоставляет заданные доли с порядком фаз в исходной таблице.
            /// </summary>
            public PhaseMaterialState CreateState(double temperature, string[] phaseNames, double[] fractions)
            {
                var orderedFractions = new double[Phases.Length];
                for (var i = 0; i < phaseNames.Length; i++)
                {
                    var index = Array.IndexOf(Phases, phaseNames[i]);
                    orderedFractions[index] = fractions[i];
                }

                return new PhaseState(temperature, orderedFractions);
            }

            /// <summary>
            /// Преобразует таблицы в реакции, сохраняя порядок направлений и реакций внутри них.
            /// </summary>
            public IEnumerable<PhaseReaction> CreateReactions(params string[] directions)
            {
                foreach (var direction in directions)
                {
                    foreach (var reaction in Reactions)
                    {
                        var description = reaction.Name.Split(' ', 2);
                        if (description[0] != direction)
                            continue;

                        var phaseNames = description[1].Split('-', 2);
                        var source = Array.IndexOf(Phases, phaseNames[0]);
                        var product = Array.IndexOf(Phases, phaseNames[1]);
                        var temperatures = reaction.Rows.Select(row => row[0]).ToArray();
                        if (reaction.FractionLevels.Length == 0)
                        {
                            var targets = reaction.Rows.Select(row => row[1]).ToArray();
                            yield return new KostinenReaction(reaction.Name, source, product, temperatures, targets);
                            continue;
                        }

                        var times = new double[temperatures.Length, reaction.FractionLevels.Length];
                        for (var row = 0; row < temperatures.Length; row++)
                        {
                            for (var column = 0; column < reaction.FractionLevels.Length; column++)
                                times[row, column] = reaction.Rows[row][column + 1];
                        }

                        yield return new AvramiReaction(reaction.Name, source, product, temperatures, reaction.FractionLevels, times);
                    }
                }
            }
        }

        private sealed class LegacyReaction
        {
            public required string Name { get; init; }
            public required double[] FractionLevels { get; init; }
            public required double[][] Rows { get; init; }
        }

        private sealed class PhaseState(double temperature, ReadOnlySpan<double> fractions) : PhaseMaterialState(temperature, fractions)
        {
        }

        private sealed class TemperatureRateReaction(int source, int product, double[] temperatures) : PhaseReaction("temperature rate", source, product, temperatures)
        {
            protected override double CalculateIncrement(in PhaseMaterialState state, double timeStep) => state.Temperature * timeStep / 1000.0;
        }
    }
}
