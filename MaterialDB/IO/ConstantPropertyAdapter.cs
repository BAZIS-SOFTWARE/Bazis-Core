using System.Data;
using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.IO;

public sealed class ConstantPropertyAdapter<TState> where TState : IMaterialState
{
    public const string ValueColumn = "Value";

    /// <summary>
    /// Создаёт редактируемую таблицу с одним значением константы.
    /// </summary>
    public DataTable CreateTable(ConstantProperty<TState> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var table = new DataTable();
        table.Columns.Add(ValueColumn, typeof(double));
        table.Rows.Add(property.Value);
        return table;
    }

    /// <summary>
    /// Создаёт константу из зафиксированного значения в единственной текущей строке таблицы.
    /// </summary>
    public ConstantProperty<TState> BuildProperty(DataTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        var valueColumn = table.Columns[ValueColumn];
        if (table.Columns.Count != 1 || valueColumn is null || valueColumn.DataType != typeof(double))
            throw new ArgumentException("The table must contain one double column named Value.", nameof(table));

        var rows = table.AsEnumerable()
            .Where(row => row.RowState != DataRowState.Deleted)
            .ToArray();
        if (rows.Length != 1)
            throw new ArgumentException("The table must contain exactly one current row.", nameof(table));

        var value = rows[0].Field<double?>(valueColumn, DataRowVersion.Current);
        if (value is null)
            throw new ArgumentException("The Value cell must contain a number.", nameof(table));

        return new ConstantProperty<TState>(value.Value);
    }
}
