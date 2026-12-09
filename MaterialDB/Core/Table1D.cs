using MaterialDB.Utilities;

namespace MaterialDB.Core
{
    public sealed class Table1D
    {
        private readonly double[] _temperatures;
        private readonly double[] _values;

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal double this[int temperatureIndex] => Volatile.Read(ref _values[temperatureIndex]);

        public Table1D(double[] temperatures, double[] values)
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
        /// Возвращает сохранённое значение в узле с заданными координатами.
        /// </summary>
        internal double GetPropertyTableValue(double temperature)
        {
            ref var nodeValue = ref GetNodeValueReference(temperature);
            return Volatile.Read(ref nodeValue);
        }

        /// <summary>
        /// Изменяет значение в существующем узле без изменения осей таблицы.
        /// </summary>
        internal void SetPropertyTableValue(double temperature, double value)
        {
            if (!double.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The property value must be finite.");

            ref var nodeValue = ref GetNodeValueReference(temperature);
            Volatile.Write(ref nodeValue, value);
        }

        /// <summary>
        /// Находит элемент массива, соответствующий существующему узлу.
        /// </summary>
        private ref double GetNodeValueReference(double temperature)
        {
            var temperatureIndex = Array.BinarySearch(_temperatures, temperature);
            if (temperatureIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(temperature), temperature, "No table node has the specified temperature.");

            return ref _values[temperatureIndex];
        }

        /// <summary>
        /// Возвращает значение в узле таблицы или интерполирует между соседними узлами.
        /// </summary>
        public double Evaluate(double temperature)
        {
            var interval = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", nameof(temperature));

            return interval.Interpolate(this[interval.LowerIndex], this[interval.UpperIndex]);
        }
    }
}
