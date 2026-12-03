using MaterialDB.Utilities;

namespace MaterialDB.Core
{
    internal sealed class TemperatureTable2D
    {
        private readonly string _secondAxisName;
        private readonly double[] _temperatures;
        private readonly double[] _secondAxis;
        private readonly double[,] _values;

        internal ReadOnlySpan<double> Temperatures => _temperatures;
        internal ReadOnlySpan<double> SecondAxis => _secondAxis;
        internal double this[int temperatureIndex, int secondAxisIndex] => _values[temperatureIndex, secondAxisIndex];

        public TemperatureTable2D(double[] temperatures, double[] secondAxis, double[,] values, string secondAxisName, string axisParameterName, string valuesParameterName, double minimumAxisValue = double.NegativeInfinity)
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
        public double Evaluate(double temperature, double coordinate, string parameterName)
        {
            var columns = LinearInterpolation.FindInterval(_secondAxis, coordinate, _secondAxisName, parameterName);
            var rows = LinearInterpolation.FindInterval(_temperatures, temperature, "temperature", parameterName);

            var lowerValue = rows.Interpolate(_values[rows.LowerIndex, columns.LowerIndex], _values[rows.UpperIndex, columns.LowerIndex]);

            if (columns.LowerIndex == columns.UpperIndex)
                return lowerValue;

            var upperValue = rows.Interpolate(_values[rows.LowerIndex, columns.UpperIndex], _values[rows.UpperIndex, columns.UpperIndex]);

            return columns.Interpolate(lowerValue, upperValue);
        }
    }
}
