using MaterialDB.Utilities;

namespace MaterialDB.Core
{
    internal sealed class Table2D
    {
        private readonly string _secondAxisName;
        private readonly double[] _temperatures;
        private readonly double[] _secondAxis;
        private readonly double[,] _values;

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal ReadOnlySpan<double> SecondAxis => _secondAxis;

        // впервые вижу такое решение. В будущем нужно посмотреть как оно себя покажет
        internal double this[int temperatureIndex, int secondAxisIndex] => Volatile.Read(ref _values[temperatureIndex, secondAxisIndex]);

        public Table2D(double[] temperatures, double[] secondAxis, double[,] values, string secondAxisName, string axisParameterName, string valuesParameterName, double minimumAxisValue = double.NegativeInfinity)
        {
            ArgumentNullException.ThrowIfNull(temperatures);
            ArgumentNullException.ThrowIfNull(secondAxis, axisParameterName);
            ArgumentNullException.ThrowIfNull(values, valuesParameterName);

            if (values.GetLength(0) != temperatures.Length || values.GetLength(1) != secondAxis.Length)
                throw new ArgumentException($"The table dimensions must match the temperature and {secondAxisName} axes.", valuesParameterName);

            _secondAxisName = secondAxisName;
            _secondAxis = LinearInterpolation.CopyValidatedAxis(secondAxis, secondAxisName, axisParameterName);
            if (_secondAxis[0] < minimumAxisValue)
                throw new ArgumentException($"The {secondAxisName} nodes must be at least {minimumAxisValue}.", axisParameterName);

            _temperatures = LinearInterpolation.CopyValidatedAxis(temperatures, "temperature", nameof(temperatures));

            _values = new double[_temperatures.Length, _secondAxis.Length];
            Array.Copy(values, _values, values.Length);
            foreach (var value in _values)
            {
                if (!double.IsFinite(value))
                    throw new ArgumentException("Property values must be finite.", valuesParameterName);
            }
        }

        /// <summary>
        /// Возвращает сохранённое значение в узле с заданными координатами.
        /// </summary>
        internal double GetPropertyTableValue(double temperature, double secondCoordinate)
        {
            ref var nodeValue = ref GetNodeValueReference(temperature, secondCoordinate);
            return Volatile.Read(ref nodeValue);
        }

        /// <summary>
        /// Изменяет значение в существующем узле без изменения осей таблицы.
        /// </summary>
        internal void SetPropertyTableValue(double temperature, double secondCoordinate, double value)
        {
            if (!double.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The property value must be finite.");

            ref var nodeValue = ref GetNodeValueReference(temperature, secondCoordinate);
            Volatile.Write(ref nodeValue, value);
        }

        /// <summary>
        /// Находит элемент массива, соответствующий существующему узлу.
        /// </summary>
        private ref double GetNodeValueReference(double temperature, double secondCoordinate)
        {
            var temperatureIndex = Array.BinarySearch(_temperatures, temperature);
            if (temperatureIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(temperature), temperature, "No table node has the specified temperature.");

            var secondAxisIndex = Array.BinarySearch(_secondAxis, secondCoordinate);
            if (secondAxisIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(secondCoordinate), secondCoordinate, $"No table node has the specified {_secondAxisName}.");

            return ref _values[temperatureIndex, secondAxisIndex];
        }

        /// <summary>
        /// Интерполирует по температуре в столбцах, затем по координате второй оси.
        /// </summary>
        public double Evaluate(double temperature, double coordinate, string parameterName)
        {
            var columns = LinearInterpolation.FindInterval(_secondAxis, coordinate, _secondAxisName, parameterName);
            var rows = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", parameterName);

            var lowerValue = rows.Interpolate(this[rows.LowerIndex, columns.LowerIndex], this[rows.UpperIndex, columns.LowerIndex]);

            if (columns.LowerIndex == columns.UpperIndex)
                return lowerValue;

            var upperValue = rows.Interpolate(this[rows.LowerIndex, columns.UpperIndex], this[rows.UpperIndex, columns.UpperIndex]);

            return columns.Interpolate(lowerValue, upperValue);
        }
    }
}
