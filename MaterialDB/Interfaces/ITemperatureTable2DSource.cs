using MaterialDB.Core;
using MaterialDB.State;

namespace MaterialDB.Interfaces;

/// <summary>
/// Обозначает свойство, заданное двумерной температурной таблицей.
/// </summary>
public interface ITemperatureTable2DSource<TState> where TState : IMaterialState
{
    internal TemperatureTable2D Table { get; }
}
