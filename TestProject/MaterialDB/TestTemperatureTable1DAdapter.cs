using System.Data;
using MaterialDB.IO;
using MaterialDB.MaterialProperties;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestTemperatureTable1DAdapter
    {
        private readonly TemperatureTable1DAdapter adapter = new();

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void EditedDataCreatesIndependentTemperatureTable(bool moveValueColumn)
        {
            var temperatures = new[] { 300.0, 400.0 };
            var values = new[] { 1000.0, 1200.0 };
            var original = new TemperatureTable1D(temperatures, values);
            var table = adapter.CreateTable(original);
            var temperatureColumn = table.Columns[TemperatureTable1DAdapter.TemperatureColumn]!;
            var valueColumn = table.Columns[TemperatureTable1DAdapter.ValueColumn]!;

            Assert.AreEqual(typeof(double), temperatureColumn.DataType);
            Assert.AreEqual(typeof(double), valueColumn.DataType);
            Assert.AreEqual(400.0, table.Rows[1].Field<double>(temperatureColumn));
            Assert.AreEqual(1200.0, table.Rows[1].Field<double>(valueColumn));

            if (moveValueColumn)
                valueColumn.SetOrdinal(0);

            table.Rows[1][valueColumn] = 1400.0;
            var replacement = adapter.BuildTable(table);
            table.Rows[1][valueColumn] = 1600.0;

            Assert.AreEqual(1100.0, original.Evaluate(350.0));
            Assert.AreEqual(1200.0, replacement.Evaluate(350.0));
        }

        [TestMethod]
        public void BuildTableUsesCurrentRows()
        {
            var temperatures = new[] { 300.0, 350.0, 400.0 };
            var values = new[] { 1000.0, 1800.0, 1200.0 };
            var original = new TemperatureTable1D(temperatures, values);
            var table = adapter.CreateTable(original);
            table.AcceptChanges();
            table.Rows[1].Delete();

            var lastRow = table.Rows[2];
            lastRow.BeginEdit();
            lastRow[TemperatureTable1DAdapter.ValueColumn] = 1400.0;

            var replacement = adapter.BuildTable(table);
            Assert.AreEqual(1100.0, replacement.Evaluate(350.0));

            lastRow.EndEdit();
            replacement = adapter.BuildTable(table);
            Assert.AreEqual(1200.0, replacement.Evaluate(350.0));
        }

        [TestMethod]
        [DataRow("Temperature")]
        [DataRow("Value")]
        public void BuildTableRejectsEmptyCell(string columnName)
        {
            var temperatures = new[] { 300.0, 400.0 };
            var values = new[] { 1000.0, 1200.0 };
            var sourceTable = new TemperatureTable1D(temperatures, values);
            var table = adapter.CreateTable(sourceTable);
            table.Rows[1][columnName] = DBNull.Value;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildTable(table));
            StringAssert.Contains(exception.Message, "Row 2");
        }

        [TestMethod]
        [DataRow(300.0)]
        [DataRow(290.0)]
        public void BuildTableRejectsUnorderedTemperatureAxis(double secondTemperature)
        {
            var table = new DataTable();
            table.Columns.Add(TemperatureTable1DAdapter.TemperatureColumn, typeof(double));
            table.Columns.Add(TemperatureTable1DAdapter.ValueColumn, typeof(double));
            table.Rows.Add(300.0, 1000.0);
            table.Rows.Add(secondTemperature, 1200.0);

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildTable(table));
            StringAssert.Contains(exception.Message, "strictly increasing");
        }

        [TestMethod]
        public void BuildTableRejectsInvalidSchema()
        {
            var table = new DataTable();
            table.Columns.Add(TemperatureTable1DAdapter.TemperatureColumn, typeof(double));
            table.Columns.Add(TemperatureTable1DAdapter.ValueColumn, typeof(string));

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildTable(table));
            Assert.AreEqual("table", exception.ParamName);
        }
    }
}
