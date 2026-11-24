using MaterialDB.Core;

namespace MaterialDB.Properties;

/// <summary>
/// Обозначает свойство, заданное двумерной температурной таблицей.
/// </summary>
public interface ITemperatureTable2DSource<TState> where TState : IMaterialState
{
    internal TemperatureTable2DProperty<TState> Table { get; }
}
