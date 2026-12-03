using MaterialDB.Core;
using MaterialDB.Interfaces;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    /// <summary>
    /// Вычисляет свойство билинейной интерполяцией по температуре и второй координате состояния.
    /// </summary>
    public sealed class Tabled2DProperty<TState> : IMaterialProperty<TState>, ITemperatureTable2DSource<TState> where TState : IMaterialState
    {
        private readonly TemperatureTable2D _table;
        private readonly Func<TState, double?> _getSecondCoordinate;

        TemperatureTable2D ITemperatureTable2DSource<TState>.Table => _table;

        /// <summary>
        /// Создаёт таблицу с температурными строками и узлами второй оси в столбцах.
        /// </summary>
        public Tabled2DProperty(double[] temperatures, double[] secondAxis, double[,] values, string secondAxisName, Func<TState, double?> getSecondCoordinate, double minimumAxisValue = double.NegativeInfinity)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(secondAxisName);
            ArgumentNullException.ThrowIfNull(getSecondCoordinate);
            if (double.IsNaN(minimumAxisValue))
                throw new ArgumentOutOfRangeException(nameof(minimumAxisValue), "The minimum axis value cannot be NaN.");

            _getSecondCoordinate = getSecondCoordinate;
            _table = new TemperatureTable2D(temperatures, secondAxis, values, secondAxisName, nameof(secondAxis), nameof(values), minimumAxisValue);
        }

        /// <summary>
        /// Интерполирует свойство по температуре и второй координате текущего состояния.
        /// </summary>
        public double Evaluate(in TState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            var coordinate = _getSecondCoordinate(state);
            if (coordinate is null)
                throw new ArgumentException("The material state must provide the second axis coordinate.", nameof(state));

            return _table.Evaluate(state.Temperature, coordinate.Value, nameof(state));
        }
    }
}
