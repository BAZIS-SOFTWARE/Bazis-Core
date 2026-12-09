using MaterialDB.Core;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    /// <summary>
    /// Вычисляет свойство линейной интерполяцией по температуре.
    /// </summary>
    public sealed class Tabled1DProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private readonly Table1D _table;

        /// <summary>
        /// Задаёт таблицу значений свойства по температуре.
        /// </summary>
        public Tabled1DProperty(Table1D table)
        {
            _table = table ?? throw new ArgumentNullException(nameof(table));
        }

        /// <summary>
        /// Возвращает значение свойства в существующем узле таблицы без интерполяции.
        /// </summary>
        public double GetPropertyTableValue(double temperature)
        {
            return _table.GetPropertyTableValue(temperature);
        }

        /// <summary>
        /// Изменяет значение свойства в существующем узле таблицы.
        /// </summary>
        public void SetPropertyTableValue(double temperature, double value)
        {
            _table.SetPropertyTableValue(temperature, value);
        }

        /// <summary>
        /// Возвращает значение свойства при температуре текущего состояния.
        /// </summary>
        public double Evaluate(in TState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            return _table.Evaluate(state.Temperature);
        }
    }
}
