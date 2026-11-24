using System.Data;
using MaterialDB.Core;
using MaterialDB.IO;
using MaterialDB.Properties;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestTemperatureTable1DAdapter
    {
        private readonly TemperatureTable1DAdapter<FluidMaterialState> adapter = new();

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void EditedTableCreatesIndependentProperty(bool moveValueColumn)
        {
            var temperatures = new[] { 300.0, 400.0 };
            var values = new[] { 1000.0, 1200.0 };
            var original = new TemperatureTable1DProperty<FluidMaterialState>(temperatures, values);
            var table = adapter.CreateTable(original);
            var temperatureColumn = table.Columns[TemperatureTable1DAdapter<FluidMaterialState>.TemperatureColumn]!;
            var valueColumn = table.Columns[TemperatureTable1DAdapter<FluidMaterialState>.ValueColumn]!;

            Assert.AreEqual(typeof(double), temperatureColumn.DataType);
            Assert.AreEqual(typeof(double), valueColumn.DataType);
            Assert.AreEqual(400.0, table.Rows[1].Field<double>(temperatureColumn));
            Assert.AreEqual(1200.0, table.Rows[1].Field<double>(valueColumn));

            if (moveValueColumn)
                valueColumn.SetOrdinal(0);

            table.Rows[1][valueColumn] = 1400.0;
            var replacement = adapter.BuildProperty(table);
            table.Rows[1][valueColumn] = 1600.0;

            var state = new TestFluidState { Temperature = 350.0 };
            Assert.AreEqual(1100.0, original.Evaluate(state));
            Assert.AreEqual(1200.0, replacement.Evaluate(state));
        }

        [TestMethod]
        public void BuildPropertyUsesCurrentRows()
        {
            var temperatures = new[] { 300.0, 350.0, 400.0 };
            var values = new[] { 1000.0, 1800.0, 1200.0 };
            var original = new TemperatureTable1DProperty<FluidMaterialState>(temperatures, values);
            var table = adapter.CreateTable(original);
            table.AcceptChanges();
            table.Rows[1].Delete();

            var lastRow = table.Rows[2];
            lastRow.BeginEdit();
            lastRow[TemperatureTable1DAdapter<FluidMaterialState>.ValueColumn] = 1400.0;

            var state = new TestFluidState { Temperature = 350.0 };
            var replacement = adapter.BuildProperty(table);
            Assert.AreEqual(1100.0, replacement.Evaluate(state));

            lastRow.EndEdit();
            replacement = adapter.BuildProperty(table);
            Assert.AreEqual(1200.0, replacement.Evaluate(state));
        }

        [TestMethod]
        [DataRow("Temperature")]
        [DataRow("Value")]
        public void BuildPropertyRejectsEmptyCell(string columnName)
        {
            var temperatures = new[] { 300.0, 400.0 };
            var values = new[] { 1000.0, 1200.0 };
            var property = new TemperatureTable1DProperty<FluidMaterialState>(temperatures, values);
            var table = adapter.CreateTable(property);
            table.Rows[1][columnName] = DBNull.Value;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "Row 2");
        }

        [TestMethod]
        [DataRow(300.0)]
        [DataRow(290.0)]
        public void BuildPropertyRejectsUnorderedTemperatureAxis(double secondTemperature)
        {
            var table = new DataTable();
            table.Columns.Add(TemperatureTable1DAdapter<FluidMaterialState>.TemperatureColumn, typeof(double));
            table.Columns.Add(TemperatureTable1DAdapter<FluidMaterialState>.ValueColumn, typeof(double));
            table.Rows.Add(300.0, 1000.0);
            table.Rows.Add(secondTemperature, 1200.0);

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "strictly increasing");
        }

        [TestMethod]
        public void BuildPropertyRejectsInvalidSchema()
        {
            var table = new DataTable();
            table.Columns.Add(TemperatureTable1DAdapter<FluidMaterialState>.TemperatureColumn, typeof(double));
            table.Columns.Add(TemperatureTable1DAdapter<FluidMaterialState>.ValueColumn, typeof(string));

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            Assert.AreEqual("table", exception.ParamName);
        }

        private sealed class TestFluidState : FluidMaterialState { }
    }
}
