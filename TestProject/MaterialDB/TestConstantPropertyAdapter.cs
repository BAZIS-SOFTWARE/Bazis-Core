using System.Data;
using MaterialDB.IO;
using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestConstantPropertyAdapter
    {
        private readonly ConstantPropertyAdapter<FluidMaterialState> adapter = new();

        [TestMethod]
        [DataRow(12.0)]
        [DataRow(0.0)]
        public void SetConstantPropertyValueUpdatesExistingProperty(double value)
        {
            var property = new ConstantProperty<FluidMaterialState>(5.0);
            var state = new FluidMaterialState { Temperature = 300.0 };

            property.SetConstantPropertyValue(value);

            Assert.AreEqual(value, property.Value);
            Assert.AreEqual(value, property.Evaluate(state));
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        public void NonFiniteConstantEditKeepsExistingValue(double value)
        {
            var property = new ConstantProperty<FluidMaterialState>(5.0);
            var state = new FluidMaterialState { Temperature = 300.0 };

            var exception = Assert.ThrowsException<ArgumentException>(() => property.SetConstantPropertyValue(value));

            Assert.AreEqual("value", exception.ParamName);
            Assert.AreEqual(5.0, property.Value);
            Assert.AreEqual(5.0, property.Evaluate(state));
        }

        [TestMethod]
        [DataRow(5.5, 12.0)]
        [DataRow(-3.0, 0.0)]
        public void EditedTableCreatesIndependentConstant(double initialValue, double editedValue)
        {
            var original = new ConstantProperty<FluidMaterialState>(initialValue);
            var table = adapter.CreateTable(original);
            var column = table.Columns[ConstantPropertyAdapter<FluidMaterialState>.ValueColumn]!;

            Assert.AreEqual(1, table.Columns.Count);
            Assert.AreEqual(1, table.Rows.Count);
            Assert.AreEqual(typeof(double), column.DataType);
            Assert.AreEqual(initialValue, table.Rows[0].Field<double>(column));

            table.Rows[0][column] = editedValue;
            var replacement = adapter.BuildProperty(table);
            table.Rows[0][column] = 100.0;

            var cold = new FluidMaterialState { Temperature = 300.0 };
            var hot = new FluidMaterialState { Temperature = 400.0 };
            Assert.AreEqual(initialValue, original.Evaluate(cold));
            Assert.AreEqual(editedValue, replacement.Evaluate(cold));
            Assert.AreEqual(editedValue, replacement.Evaluate(hot));
        }

        [TestMethod]
        public void BuildPropertyUsesOnlyCommittedValueOfCurrentRow()
        {
            var original = new ConstantProperty<FluidMaterialState>(5.0);
            var table = adapter.CreateTable(original);
            table.Rows.Add(15.0);
            table.AcceptChanges();
            table.Rows[1].Delete();

            var editedRow = table.Rows[0];
            editedRow.BeginEdit();
            editedRow[0] = 20.0;

            var state = new FluidMaterialState { Temperature = 300.0 };
            var beforeCommit = adapter.BuildProperty(table);
            Assert.AreEqual(5.0, beforeCommit.Evaluate(state));

            editedRow.EndEdit();
            var afterCommit = adapter.BuildProperty(table);
            Assert.AreEqual(20.0, afterCommit.Evaluate(state));
        }

        [TestMethod]
        [DataRow("Other", typeof(double), false)]
        [DataRow("Value", typeof(string), false)]
        [DataRow("Value", typeof(double), true)]
        public void BuildPropertyRejectsInvalidColumnSchema(string columnName, Type columnType, bool addColumn)
        {
            var table = new DataTable();
            table.Columns.Add(columnName, columnType);
            if (addColumn)
                table.Columns.Add("Extra", typeof(double));

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "one double column named Value");
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(2)]
        public void BuildPropertyRejectsInvalidRowCount(int count)
        {
            var table = new DataTable();
            table.Columns.Add(ConstantPropertyAdapter<FluidMaterialState>.ValueColumn, typeof(double));
            for (var i = 0; i < count; i++)
                table.Rows.Add(5.0);

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "exactly one current row");
        }

        [TestMethod]
        public void BuildPropertyRejectsEmptyValue()
        {
            var original = new ConstantProperty<FluidMaterialState>(5.0);
            var table = adapter.CreateTable(original);
            table.Rows[0][0] = DBNull.Value;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "Value cell");
        }

        [TestMethod]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        [DataRow(double.NegativeInfinity)]
        public void BuildPropertyRejectsNonFiniteValue(double value)
        {
            var original = new ConstantProperty<FluidMaterialState>(5.0);
            var table = adapter.CreateTable(original);
            table.Rows[0][0] = value;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            Assert.AreEqual("value", exception.ParamName);
        }
    }
}
