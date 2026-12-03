using MaterialDB.Core;
using MaterialDB.State;
using MaterialDB.Utilities;

namespace MaterialDB.MaterialProperties
{
    public sealed class TemperaturePhaseTableProperty : IMaterialProperty<PhaseMaterialState>
    {
        private const double PhaseFractionSumTolerance = 1e-6;

        private readonly double[] _temperatures;
        private readonly double[,] _values;

        public int PhaseCount => _values.GetLength(1);

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal double this[int temperatureIndex, int phaseIndex] => _values[temperatureIndex, phaseIndex];

        /// <summary>
        /// Задаёт общую температурную ось и матрицу значений в порядке фаз материала.
        /// </summary>
        public TemperaturePhaseTableProperty(double[] temperatures, double[,] values)
        {
            ArgumentNullException.ThrowIfNull(temperatures);
            ArgumentNullException.ThrowIfNull(values);

            var phaseCount = values.GetLength(1);
            if (values.GetLength(0) != temperatures.Length || phaseCount == 0)
                throw new ArgumentException("The matrix must contain one row per temperature and at least one phase column.", nameof(values));

            _temperatures = LinearInterpolation.CopyValidatedAxis(temperatures, "temperature", nameof(temperatures));
            _values = new double[_temperatures.Length, phaseCount];
            Array.Copy(values, _values, values.Length);
            foreach (var value in _values)
            {
                if (!double.IsFinite(value))
                    throw new ArgumentException("Property values must be finite.", nameof(values));
            }
        }

        /// <summary>
        /// Интерполирует значения по температуре и вычисляет взвешенную сумму по фазовым долям.
        /// Сумма долей должна быть равна единице в пределах допуска.
        /// </summary>
        public double Evaluate(in PhaseMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            var fractions = state.PhaseFractions.Span;
            if (fractions.Length != PhaseCount)
                throw new ArgumentException("The number of phase fractions must match the number of phase columns.", nameof(state));

            var totalFraction = 0.0;
            foreach (var fraction in fractions)
            {
                if (!double.IsFinite(fraction) || fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Phase fractions must be finite and between zero and one.", nameof(state));

                totalFraction += fraction;
            }

            if (Math.Abs(totalFraction - 1.0) > PhaseFractionSumTolerance)
                throw new ArgumentException($"Phase fractions must sum to one within {PhaseFractionSumTolerance:G}. The actual sum is {totalFraction:G17}.", nameof(state));

            var temperature = state.Temperature;
            var interval = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", nameof(state));
            var value = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                if (fractions[i] == 0.0)
                    continue;

                var phaseValue = interval.Interpolate(_values[interval.LowerIndex, i], _values[interval.UpperIndex, i]);
                value += fractions[i] * phaseValue;
            }

            return value;
        }
    }
}
