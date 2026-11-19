using MaterialDB.Core;

namespace MaterialDB.Properties
{
    internal class ConstantProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private readonly double _value;

        public ConstantProperty(double value)
        {
            _value = value;
        }

        public double Evaluate(in TState state) => _value;
    }

    public sealed class TemperatureTableProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private readonly double[] _temperatures;
        private readonly double[] _values;

        public TemperatureTableProperty(double[] temperatures, double[] values)
            : this(temperatures, values, shareValidatedTemperatureAxis: false)
        {
        }

        /// <summary>
        /// Для столбца двумерной таблицы использует уже проверенную ось, принадлежащую таблице.
        /// </summary>
        internal TemperatureTableProperty(double[] temperatures, double[] values, bool shareValidatedTemperatureAxis)
        {
            if (shareValidatedTemperatureAxis)
            {
                _temperatures = temperatures;
            }
            else
            {
                ArgumentNullException.ThrowIfNull(temperatures);
                ArgumentNullException.ThrowIfNull(values);

                if (values.Length != temperatures.Length)
                    throw new ArgumentException("The number of values must match the number of temperatures.", nameof(values));

                _temperatures = temperatures.ToArray();
                LinearInterpolation.ValidateAxisNodes(_temperatures, "temperature", nameof(temperatures));
            }

            _values = values.ToArray();
            foreach (var value in _values)
            {
                if (!double.IsFinite(value))
                    throw new ArgumentException("Property values must be finite.", nameof(values));
            }
        }

        /// <summary>
        /// Возвращает значение в узле таблицы или линейно интерполирует между соседними узлами.
        /// </summary>
        public double Evaluate(in TState state)
        {
            var temperature = state.Temperature;
            LinearInterpolation.ValidateCoordinate(_temperatures, temperature, "temperature", nameof(state));

            LinearInterpolation.FindNodes(_temperatures, temperature, out var lower, out var upper);
            if (lower == upper)
                return _values[lower];

            return LinearInterpolation.Between(temperature, _temperatures[lower], _temperatures[upper], _values[lower], _values[upper]);
        }
    }

    internal sealed class TemperatureTable2D<TState> where TState : IMaterialState
    {
        private readonly string _secondAxisName;
        private readonly double[] _secondAxis;
        private readonly TemperatureTableProperty<TState>[] _columns;

        public TemperatureTable2D(double[] temperatures, double[] secondAxis, double[,] values, string secondAxisName, string axisParameterName, string valuesParameterName, double minimumAxisValue = double.NegativeInfinity)
        {
            ArgumentNullException.ThrowIfNull(temperatures);
            ArgumentNullException.ThrowIfNull(secondAxis, axisParameterName);
            ArgumentNullException.ThrowIfNull(values, valuesParameterName);

            if (values.GetLength(0) != temperatures.Length || values.GetLength(1) != secondAxis.Length)
                throw new ArgumentException($"The table dimensions must match the temperature and {secondAxisName} axes.", valuesParameterName);

            _secondAxisName = secondAxisName;
            _secondAxis = secondAxis.ToArray();
            LinearInterpolation.ValidateAxisNodes(_secondAxis, secondAxisName, axisParameterName);
            if (_secondAxis[0] < minimumAxisValue)
                throw new ArgumentException($"The {secondAxisName} nodes must be at least {minimumAxisValue}.", axisParameterName);

            var sharedTemperatures = temperatures.ToArray();
            LinearInterpolation.ValidateAxisNodes(sharedTemperatures, "temperature", nameof(temperatures));

            _columns = new TemperatureTableProperty<TState>[_secondAxis.Length];
            for (var column = 0; column < _secondAxis.Length; column++)
            {
                var columnValues = new double[sharedTemperatures.Length];
                for (var row = 0; row < columnValues.Length; row++)
                    columnValues[row] = values[row, column];

                _columns[column] = new TemperatureTableProperty<TState>(sharedTemperatures, columnValues, shareValidatedTemperatureAxis: true);
            }
        }

        /// <summary>
        /// Интерполирует по температуре в столбцах, затем по координате второй оси.
        /// </summary>
        public double Evaluate(in TState state, double coordinate)
        {
            LinearInterpolation.ValidateCoordinate(_secondAxis, coordinate, _secondAxisName, nameof(state));

            LinearInterpolation.FindNodes(_secondAxis, coordinate, out var lower, out var upper);
            if (lower == upper)
                return _columns[lower].Evaluate(in state);

            var lowerValue = _columns[lower].Evaluate(in state);
            var upperValue = _columns[upper].Evaluate(in state);
            return LinearInterpolation.Between(coordinate, _secondAxis[lower], _secondAxis[upper], lowerValue, upperValue);
        }
    }

    internal static class LinearInterpolation
    {
        /// <summary>
        /// Проверяет, что на оси есть хотя бы два узла с конечными, строго возрастающими координатами.
        /// </summary>
        public static void ValidateAxisNodes(double[] axis, string axisName, string parameterName)
        {
            if (axis.Length < 2)
                throw new ArgumentException($"The {axisName} axis requires at least two points.", parameterName);

            for (var i = 0; i < axis.Length; i++)
            {
                if (!double.IsFinite(axis[i]) || (i > 0 && axis[i] <= axis[i - 1]))
                    throw new ArgumentException($"The {axisName} nodes must be finite and strictly increasing.", parameterName);
            }
        }

        /// <summary>
        /// Проверяет, что координата конечна и лежит в диапазоне оси, включая крайние узлы.
        /// </summary>
        public static void ValidateCoordinate(double[] axis, double coordinate, string axisName, string parameterName)
        {
            if (!double.IsFinite(coordinate) || coordinate < axis[0] || coordinate > axis[^1])
                throw new ArgumentOutOfRangeException(parameterName, coordinate, $"The coordinate on the {axisName} axis must be in [{axis[0]}, {axis[^1]}].");
        }

        /// <summary>
        /// Находит соседние узлы на возрастающей оси. Координата должна лежать в диапазоне оси.
        /// При точном совпадении оба индекса указывают на один узел.
        /// </summary>
        public static void FindNodes(double[] axis, double coordinate, out int lower, out int upper)
        {
            var index = Array.BinarySearch(axis, coordinate);
            if (index >= 0)
            {
                lower = index;
                upper = index;
                return;
            }

            upper = ~index;
            lower = upper - 1;
        }

        /// <summary>
        /// Интерполирует значение между двумя соседними узлами с возрастающими координатами.
        /// </summary>
        public static double Between(double coordinate, double lowerCoordinate, double upperCoordinate, double lowerValue, double upperValue)
        {
            var interval = upperCoordinate - lowerCoordinate;
            var fraction = double.IsPositiveInfinity(interval)
                ? (0.5 * coordinate - 0.5 * lowerCoordinate) / (0.5 * upperCoordinate - 0.5 * lowerCoordinate)
                : (coordinate - lowerCoordinate) / interval;
            return (1.0 - fraction) * lowerValue + fraction * upperValue;
        }
    }
}
