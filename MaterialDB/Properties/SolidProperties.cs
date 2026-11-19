using MaterialDB.Core;

namespace MaterialDB.Properties
{
    public sealed class PhaseTemperatureTableProperty : IMaterialProperty<MetallMaterialState>
    {
        private readonly TemperatureTableProperty<MetallMaterialState>[] _phaseTables;

        /// <summary>
        /// Задаёт таблицы в порядке фаз, используемом в состоянии материала.
        /// </summary>
        public PhaseTemperatureTableProperty(IReadOnlyList<TemperatureTableProperty<MetallMaterialState>> phaseTables)
        {
            ArgumentNullException.ThrowIfNull(phaseTables);
            _phaseTables = phaseTables.ToArray();

            if (_phaseTables.Length == 0 || Array.IndexOf(_phaseTables, null) >= 0)
                throw new ArgumentException("At least one phase table is required, and each phase must have a table.", nameof(phaseTables));
        }

        /// <summary>
        /// Интерполирует свойство каждой присутствующей фазы и усредняет значения по нормированным долям.
        /// </summary>
        public double Evaluate(in MetallMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            var fractions = state.PhaseFractions.Span;
            if (fractions.Length != _phaseTables.Length)
                throw new ArgumentException("The number of phase fractions must match the number of phase tables.", nameof(state));

            var totalFraction = 0.0;
            foreach (var fraction in fractions)
            {
                if (!double.IsFinite(fraction) || fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Phase fractions must be finite and between zero and one.", nameof(state));

                totalFraction += fraction;
            }

            if (totalFraction == 0.0)
                throw new ArgumentException("At least one phase fraction must be positive.", nameof(state));

            var value = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                if (fractions[i] == 0.0)
                    continue;

                var phaseValue = _phaseTables[i].Evaluate(in state);
                value += (fractions[i] / totalFraction) * phaseValue;
            }

            return value;
        }
    }
}
