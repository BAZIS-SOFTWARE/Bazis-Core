using MaterialDB.MaterialData;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    /// <summary>
    /// Модель твердости Куркина для низколегированных сталей.
    /// </summary>
    public sealed class HardnessModel
    {
        private const int RequiredPhaseCount = 5;
        private const double AusteniteHardness = 150.0;

        private readonly int _phaseCount;
        private readonly double[] _phaseHardness;
        private volatile int[] _phaseIndices = [0, 1, 2, 3, 4];

        /// <summary>
        /// Возвращает отдельную копию назначений фаз для редактирования.
        /// </summary>
        public HardnessPhaseIndices PhaseIndices
        {
            get
            {
                var indices = _phaseIndices;
                return new HardnessPhaseIndices(indices[0], indices[1], indices[2], indices[3], indices[4]);
            }
        }

        /// <summary>
        /// Вычисляет твердости фаз по содержанию элементов в массовых процентах и назначает первые пять фаз материала.
        /// Отсутствующий в составе элемент считается нулевым.
        /// </summary>
        public HardnessModel(IReadOnlyDictionary<ChemElement, float> chemicalComposition, int phaseCount)
        {
            ArgumentNullException.ThrowIfNull(chemicalComposition);
            if (phaseCount < RequiredPhaseCount)
                throw new ArgumentOutOfRangeException(nameof(phaseCount), "The Kurkin model requires at least five material phases.");

            _phaseCount = phaseCount;

            var carbon = chemicalComposition.GetValueOrDefault(ChemElement.C);
            var manganese = chemicalComposition.GetValueOrDefault(ChemElement.Mn);
            var silicon = chemicalComposition.GetValueOrDefault(ChemElement.Si);
            var molybdenum = chemicalComposition.GetValueOrDefault(ChemElement.Mo);
            var aluminum = chemicalComposition.GetValueOrDefault(ChemElement.Al);
            var copper = chemicalComposition.GetValueOrDefault(ChemElement.Cu);
            var vanadium = chemicalComposition.GetValueOrDefault(ChemElement.V);
            var titanium = chemicalComposition.GetValueOrDefault(ChemElement.Ti);
            var tungsten = chemicalComposition.GetValueOrDefault(ChemElement.W);
            var nickel = chemicalComposition.GetValueOrDefault(ChemElement.Ni);
            var chromium = chemicalComposition.GetValueOrDefault(ChemElement.Cr);
            var niobium = chemicalComposition.GetValueOrDefault(ChemElement.Nb);

            var ferriteAndPerliteHardness = 100.0 + 301.0 * carbon + 20.0 * manganese + 25.0 * silicon - 41.0 * molybdenum
                + 57.0 * aluminum - 24.0 * copper + 35.0 * vanadium + 176.0 * titanium - 6.0 * tungsten;
            var bainiteHardness = 167.0 + 214.0 * carbon + 48.0 * silicon + 35.0 * chromium + 28.0 * nickel
                + 133.0 * vanadium + 105.0 * aluminum + 274.0 * niobium;
            var martensiteHardness = 262.0 + 977.0 * carbon - 301.0 * carbon * carbon + 26.0 * silicon + 9.0 * nickel
                + 24.0 * molybdenum + 8.0 * tungsten;

            _phaseHardness = [ferriteAndPerliteHardness, ferriteAndPerliteHardness, bainiteHardness, martensiteHardness, AusteniteHardness];
        }

        /// <summary>
        /// Проверяет и применяет пять назначений фаз из таблицы.
        /// </summary>
        public void Configure(HardnessPhaseIndices phaseIndices)
        {
            ArgumentNullException.ThrowIfNull(phaseIndices);

            var indices = new[]
            {
                phaseIndices.FerriteIndex, phaseIndices.PerliteIndex, phaseIndices.BeiniteIndex,
                phaseIndices.MartensiteIndex, phaseIndices.AusteniteIndex
            };

            var assigned = new HashSet<int>();
            foreach (var index in indices)
            {
                if (index < 0 || index >= _phaseCount || !assigned.Add(index))
                    throw new ArgumentException("The five phase indices must be valid and distinct.", nameof(phaseIndices));
            }

            _phaseIndices = indices;
        }

        /// <summary>
        /// Возвращает твердость, взвешенную по текущим долям пяти назначенных фаз без перенормировки.
        /// </summary>
        public double Evaluate(PhaseMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            var phaseFractions = state.PhaseFractions.Span;
            var phaseIndices = _phaseIndices;
            var hardness = 0.0;
            for (var i = 0; i < phaseIndices.Length; i++)
            {
                var phaseIndex = phaseIndices[i];
                if (phaseIndex >= phaseFractions.Length)
                    throw new ArgumentException("The material state must contain all phases referenced by the hardness model.", nameof(state));

                var fraction = phaseFractions[phaseIndex];
                if (!double.IsFinite(fraction) || fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Hardness phase fractions must be finite and between zero and one.", nameof(state));

                hardness += fraction * _phaseHardness[i];
            }

            return hardness;
        }
    }
}
