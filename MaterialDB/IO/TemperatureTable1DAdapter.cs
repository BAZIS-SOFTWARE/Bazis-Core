using System.Data;
using MaterialDB.Core;
using MaterialDB.Properties;

namespace MaterialDB.IO;

public sealed class TemperatureTable1DAdapter<TState> where TState : IMaterialState
{
    public const string TemperatureColumn = "Temperature";
    public const string ValueColumn = "Value";

    /// <summary>
    /// Создаёт редактируемую таблицу из температурных узлов и значений свойства.
    /// </summary>
    public DataTable CreateTable(TemperatureTable1DProperty<TState> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var table = new DataTable();
        table.Columns.Add(TemperatureColumn, typeof(double));
        table.Columns.Add(ValueColumn, typeof(double));

        var temperatures = property.Temperatures;

        for (var i = 0; i < temperatures.Length; i++)
            table.Rows.Add(temperatures[i], property[i]);

        return table;
    }

    /// <summary>
    /// Создаёт свойство из текущих строк таблицы с сохранением их порядка.
    /// </summary>
    public TemperatureTable1DProperty<TState> BuildProperty(DataTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        var temperatureColumn = table.Columns[TemperatureColumn];
        var valueColumn = table.Columns[ValueColumn];

        if (table.Columns.Count != 2 ||
            temperatureColumn is null ||
            valueColumn is null ||
            temperatureColumn.DataType != typeof(double) ||
            valueColumn.DataType != typeof(double))
        {
            throw new ArgumentException("The table must contain two double columns named Temperature and Value.", nameof(table));
        }

        var rows = table.AsEnumerable()
            .Where(row => row.RowState != DataRowState.Deleted)
            .ToArray();

        var temperatures = new double[rows.Length];
        var values = new double[rows.Length];

        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            var temperature = row.Field<double?>(temperatureColumn, DataRowVersion.Current);
            var value = row.Field<double?>(valueColumn, DataRowVersion.Current);

            if (temperature is null || value is null)
                throw new ArgumentException($"Row {i + 1} must contain a temperature and a value.", nameof(table));

            temperatures[i] = temperature.Value;
            values[i] = value.Value;
        }

        return new TemperatureTable1DProperty<TState>(temperatures, values);
    }
}
