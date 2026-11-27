using System.Data;
using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.IO;

public sealed class TemperatureTable2DAdapter
{
    public const string TemperatureColumn = "Temperature";
    public const string AxisValueKey = "AxisValue";

    /// <summary>
    /// Переносит температурные узлы в строки, а узлы второй оси привязывает к столбцам значений.
    /// </summary>
    public DataTable CreateTable<TState>(ITemperatureTable2DSource<TState> property) where TState : IMaterialState
    {
        ArgumentNullException.ThrowIfNull(property);
        var sourceTable = property.Table;
        var temperatures = sourceTable.Temperatures;
        var columnCount = sourceTable.SecondAxis.Length;
        return CreateMatrixTable(temperatures, columnCount, AxisValueKey, columnIndex => sourceTable.SecondAxis[columnIndex], (rowIndex, columnIndex) => sourceTable[rowIndex, columnIndex]);
    }

    /// <summary>
    /// Записывает температурную ось и матрицу в таблицу, назначая каждому столбцу его метаданные.
    /// </summary>
    internal DataTable CreateMatrixTable(ReadOnlySpan<double> temperatures, int columnCount, string columnKey, Func<int, object> getColumnKey, Func<int, int, double> getValue)
    {
        var table = new DataTable();
        table.Columns.Add(TemperatureColumn, typeof(double));

        for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            var columnName = $"Value{columnIndex + 1}";
            var column = table.Columns.Add(columnName, typeof(double));
            column.ExtendedProperties[columnKey] = getColumnKey(columnIndex);
        }

        for (var rowIndex = 0; rowIndex < temperatures.Length; rowIndex++)
        {
            var row = table.NewRow();
            row[0] = temperatures[rowIndex];
            for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
                row[columnIndex + 1] = getValue(rowIndex, columnIndex);

            table.Rows.Add(row);
        }

        return table;
    }

    /// <summary>
    /// Восстанавливает оси и матрицу из зафиксированных ячеек и создаёт свойство через заданную фабрику.
    /// </summary>
    /// <param name="table">Таблица с температурными узлами и значениями свойства.</param>
    /// <param name="createProperty">Фабрика, принимающая температуры, координаты второй оси и матрицу значений.</param>
    public TProperty BuildProperty<TProperty>(DataTable table, Func<double[], double[], double[,], TProperty> createProperty)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(createProperty);

        var valueColumns = ReadValueColumns(table, out var temperatureColumn);
        var secondAxis = new double[valueColumns.Length];

        for (var columnIndex = 0; columnIndex < valueColumns.Length; columnIndex++)
        {
            var column = valueColumns[columnIndex];
            if (column.ExtendedProperties[AxisValueKey] is not double axisValue)
                throw new ArgumentException($"Column '{column.ColumnName}' must have a double '{AxisValueKey}' value.", nameof(table));

            secondAxis[columnIndex] = axisValue;
        }

        return BuildMatrixProperty(table, temperatureColumn, valueColumns, (temperatures, values) => createProperty(temperatures, secondAxis, values));
    }

    /// <summary>
    /// Проверяет типы столбцов и отделяет температурный столбец от столбцов значений.
    /// </summary>
    internal DataColumn[] ReadValueColumns(DataTable table, out DataColumn temperatureColumn)
    {
        var column = table.Columns[TemperatureColumn];
        if (column is null || column.DataType != typeof(double))
            throw new ArgumentException("The table must contain a double column named Temperature.", nameof(table));

        temperatureColumn = column;
        var valueColumns = table.Columns.Cast<DataColumn>()
            .Where(valueColumn => valueColumn != column)
            .ToArray();
        foreach (var valueColumn in valueColumns)
        {
            if (valueColumn.DataType != typeof(double))
                throw new ArgumentException($"Column '{valueColumn.ColumnName}' must be a double column.", nameof(table));
        }

        return valueColumns;
    }

    /// <summary>
    /// Читает зафиксированные ячейки в матрицу с заданным порядком столбцов.
    /// </summary>
    internal TProperty BuildMatrixProperty<TProperty>(DataTable table, DataColumn temperatureColumn, DataColumn[] valueColumns, Func<double[], double[,], TProperty> createProperty)
    {
        var rows = table.AsEnumerable()
            .Where(row => row.RowState != DataRowState.Deleted)
            .ToArray();
        var temperatures = new double[rows.Length];
        var values = new double[rows.Length, valueColumns.Length];

        for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            var row = rows[rowIndex];
            var temperature = row.Field<double?>(temperatureColumn, DataRowVersion.Current);
            if (temperature is null)
                throw new ArgumentException($"Row {rowIndex + 1} must contain a temperature.", nameof(table));

            temperatures[rowIndex] = temperature.Value;
            for (var columnIndex = 0; columnIndex < valueColumns.Length; columnIndex++)
            {
                var column = valueColumns[columnIndex];
                var value = row.Field<double?>(column, DataRowVersion.Current);
                if (value is null)
                    throw new ArgumentException($"Row {rowIndex + 1}, column '{column.ColumnName}' must contain a value.", nameof(table));

                values[rowIndex, columnIndex] = value.Value;
            }
        }

        return createProperty(temperatures, values);
    }
}
