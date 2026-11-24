using MaterialDB.Core;

namespace MaterialDB.Properties
{
    public sealed class ConstantProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        internal double Value { get; }

        public ConstantProperty(double value)
        {
            if (!double.IsFinite(value))
                throw new ArgumentException("The constant property value must be finite.", nameof(value));

            Value = value;
        }

        public double Evaluate(in TState state) => Value;
    }

    public sealed class TemperatureTable1DProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private readonly double[] _temperatures;
        private readonly double[] _values;

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal double this[int temperatureIndex] => _values[temperatureIndex];

        public TemperatureTable1DProperty(double[] temperatures, double[] values)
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
        public double Evaluate(in TState state)
        {
            var temperature = state.Temperature;
            var interval = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", nameof(state));

            return interval.Interpolate(_values[interval.LowerIndex], _values[interval.UpperIndex]);
        }
    }

    internal sealed class TemperatureTable2DProperty<TState> where TState : IMaterialState
    {
        private readonly string _secondAxisName;
        private readonly double[] _temperatures;
        private readonly double[] _secondAxis;
        private readonly double[,] _values;

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal ReadOnlySpan<double> SecondAxis => _secondAxis;
        internal double this[int temperatureIndex, int secondAxisIndex] => _values[temperatureIndex, secondAxisIndex];

        public TemperatureTable2DProperty(double[] temperatures, double[] secondAxis, double[,] values, string secondAxisName, string axisParameterName, string valuesParameterName, double minimumAxisValue = double.NegativeInfinity)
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
        /// Интерполирует по температуре в столбцах, затем по координате второй оси.
        /// </summary>
        public double Evaluate(in TState state, double coordinate)
        {
            var columns = LinearInterpolation.FindInterval(_secondAxis, coordinate, _secondAxisName, nameof(state));
            var temperature = state.Temperature;
            var rows = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", nameof(state));

            var lowerValue = rows.Interpolate(_values[rows.LowerIndex, columns.LowerIndex], _values[rows.UpperIndex, columns.LowerIndex]);

            if (columns.LowerIndex == columns.UpperIndex)
                return lowerValue;

            var upperValue = rows.Interpolate(_values[rows.LowerIndex, columns.UpperIndex], _values[rows.UpperIndex, columns.UpperIndex]);

            return columns.Interpolate(lowerValue, upperValue);
        }
    }

    internal static class LinearInterpolation
    {
        /// <summary>
        /// Копирует ось и проверяет число узлов, конечность и порядок координат.
        /// </summary>
        public static double[] CopyValidatedAxis(double[] axis, string axisName, string parameterName)
        {
            if (axis.Length < 2)
                throw new ArgumentException($"The {axisName} axis requires at least two points.", parameterName);

            var nodes = axis.ToArray();
            for (var i = 0; i < nodes.Length; i++)
            {
                if (!double.IsFinite(nodes[i]) || (i > 0 && nodes[i] <= nodes[i - 1]))
                    throw new ArgumentException($"The {axisName} nodes must be finite and strictly increasing.", parameterName);
            }

            return nodes;
        }

        /// <summary>
        /// Проверяет диапазон, находит узлы и вычисляет коэффициент интерполяции.
        /// </summary>
        public static InterpolationInterval FindInterval(double[] axis, double coordinate, string axisName, string parameterName)
        {
            if (!double.IsFinite(coordinate) || coordinate < axis[0] || coordinate > axis[^1])
                throw new ArgumentOutOfRangeException(parameterName, coordinate, $"The coordinate on the {axisName} axis must be in [{axis[0]}, {axis[^1]}].");

            var index = Array.BinarySearch(axis, coordinate);
            if (index >= 0)
                return new InterpolationInterval(index, index, 0.0);

            var upper = ~index;
            var lower = upper - 1;
            var lowerCoordinate = axis[lower];
            var upperCoordinate = axis[upper];
            var width = upperCoordinate - lowerCoordinate;
            var fraction = double.IsPositiveInfinity(width)
                ? (0.5 * coordinate - 0.5 * lowerCoordinate) / (0.5 * upperCoordinate - 0.5 * lowerCoordinate)
                : (coordinate - lowerCoordinate) / width;

            return new InterpolationInterval(lower, upper, fraction);
        }
    }

    internal readonly struct InterpolationInterval
    {
        private readonly double _fraction;

        public int LowerIndex { get; }
        public int UpperIndex { get; }

        public InterpolationInterval(int lowerIndex, int upperIndex, double fraction)
        {
            LowerIndex = lowerIndex;
            UpperIndex = upperIndex;
            _fraction = fraction;
        }

        /// <summary>
        /// Интерполирует значения в найденных узлах по сохранённому коэффициенту.
        /// </summary>
        public double Interpolate(double lowerValue, double upperValue)
        {
            if (LowerIndex == UpperIndex)
                return lowerValue;

            return (1.0 - _fraction) * lowerValue + _fraction * upperValue;
        }
    }
}
