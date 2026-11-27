using System.Data;
using MaterialDB.MaterialProperties;

namespace MaterialDB.IO;

public sealed class PhaseTemperatureTableAdapter
{
    public const string PhaseIndexKey = "PhaseIndex";

    private readonly TemperatureTable2DAdapter matrixAdapter = new();

    /// <summary>
    /// Создаёт таблицу с общей температурной осью и отдельным столбцом для каждой фазы.
    /// </summary>
    public DataTable CreateTable(TemperaturePhaseTableProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var temperatures = property.Temperatures;
        var phaseCount = property.PhaseCount;
        return matrixAdapter.CreateMatrixTable(temperatures, phaseCount, PhaseIndexKey, phaseIndex => phaseIndex, (rowIndex, phaseIndex) => property[rowIndex, phaseIndex]);
    }

    /// <summary>
    /// Восстанавливает свойство, определяя число фаз по столбцам значений и порядок фаз по их индексам.
    /// </summary>
    /// <param name="table">Таблица с температурными узлами и фазовыми значениями.</param>
    public TemperaturePhaseTableProperty BuildProperty(DataTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        var valueColumns = matrixAdapter.ReadValueColumns(table, out var temperatureColumn);
        var phaseCount = valueColumns.Length;
        if (phaseCount == 0)
            throw new ArgumentException("The table must contain at least one phase column.", nameof(table));

        var phaseColumns = new DataColumn[phaseCount];
        foreach (var column in valueColumns)
        {
            if (column.ExtendedProperties[PhaseIndexKey] is not int phaseIndex || phaseIndex < 0 || phaseIndex >= phaseCount)
                throw new ArgumentException($"Column '{column.ColumnName}' must have an integer '{PhaseIndexKey}' from 0 to {phaseCount - 1}.", nameof(table));

            if (phaseColumns[phaseIndex] is not null)
                throw new ArgumentException($"Phase index {phaseIndex} occurs in more than one column.", nameof(table));

            phaseColumns[phaseIndex] = column;
        }

        return matrixAdapter.BuildMatrixProperty(table, temperatureColumn, phaseColumns, (temperatures, values) => new TemperaturePhaseTableProperty(temperatures, values));
    }
}
