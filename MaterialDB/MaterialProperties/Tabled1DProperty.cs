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
        /// Возвращает значение свойства при температуре текущего состояния.
        /// </summary>
        public double Evaluate(in TState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            return _table.Evaluate(state.Temperature);
        }
    }
}
