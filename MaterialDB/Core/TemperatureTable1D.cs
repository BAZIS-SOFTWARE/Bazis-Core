using MaterialDB.Utilities;

namespace MaterialDB.Core
{
    public sealed class TemperatureTable1D
    {
        private readonly double[] _temperatures;
        private readonly double[] _values;

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal double this[int temperatureIndex] => _values[temperatureIndex];

        public TemperatureTable1D(double[] temperatures, double[] values)
        {
            ArgumentNullException.ThrowIfNull(temperatures);
            ArgumentNullException.ThrowIfNull(values);

            if (values.Length != temperatures.Length)
                throw new ArgumentException("The number of values must match the number of temperatures.", nameof(values));

            _temperatures = LinearInterpolation.CopyValidatedAxis(temperatures, "temperature", nameof(temperatures));
            _values = values.ToArray();

            foreach (var value in _values)
            {
                if (!double.IsFinite(value))
                    throw new ArgumentException("Property values must be finite.", nameof(values));
            }
        }

        /// <summary>
        /// Возвращает значение в узле таблицы или интерполирует между соседними узлами.
        /// </summary>
        public double Evaluate(double temperature)
        {
            var interval = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", nameof(temperature));

            return interval.Interpolate(_values[interval.LowerIndex], _values[interval.UpperIndex]);
        }
    }
}
