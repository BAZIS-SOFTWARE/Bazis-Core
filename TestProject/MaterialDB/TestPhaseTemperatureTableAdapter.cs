using System.Data;
using MaterialDB.IO;
using MaterialDB.MaterialProperties;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestPhaseTemperatureTableAdapter
    {
        private readonly PhaseTemperatureTableAdapter adapter = new();

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void EditedTablePreservesPhaseMapping(bool reorderColumns)
        {
            var original = CreateProperty();
            var table = adapter.CreateTable(original);
            var temperatureColumn = table.Columns[TemperatureTable2DAdapter.TemperatureColumn]!;
            var firstPhaseColumn = table.Columns[1];
            var secondPhaseColumn = table.Columns[2];

            Assert.AreEqual(3, table.Rows.Count);
            Assert.AreEqual(3, table.Columns.Count);
            Assert.AreEqual(0, firstPhaseColumn.ExtendedProperties[PhaseTemperatureTableAdapter.PhaseIndexKey]);
            Assert.AreEqual(1, secondPhaseColumn.ExtendedProperties[PhaseTemperatureTableAdapter.PhaseIndexKey]);
            Assert.AreEqual(500.0, table.Rows[1].Field<double>(temperatureColumn));
            Assert.AreEqual(30.0, table.Rows[1].Field<double>(firstPhaseColumn));
            Assert.AreEqual(60.0, table.Rows[1].Field<double>(secondPhaseColumn));

            if (reorderColumns)
            {
                secondPhaseColumn.SetOrdinal(0);
                temperatureColumn.SetOrdinal(2);
            }

            secondPhaseColumn.Caption = "Фаза B";
            table.Rows[1][secondPhaseColumn] = 100.0;
            var replacement = adapter.BuildProperty(table);
            table.Rows[1][secondPhaseColumn] = 1000.0;

            var state = new TestMetallState(400.0, 0.25, 0.75);
            Assert.AreEqual(35.0, original.Evaluate(state));
            Assert.AreEqual(50.0, replacement.Evaluate(state));
        }

        [TestMethod]
        public void RoundTripSupportsOnePhase()
        {
            var temperatures = new[] { 300.0, 500.0 };
            var values = new[,] { { 10.0 }, { 30.0 } };
            var original = new TemperaturePhaseTableProperty(temperatures, values);
            var table = adapter.CreateTable(original);
            var replacement = adapter.BuildProperty(table);

            var state = new TestMetallState(400.0, 1.0);
            Assert.AreEqual(20.0, replacement.Evaluate(state));
        }

        [TestMethod]
        [DataRow(0, "more than one column")]
        [DataRow(-1, "integer 'PhaseIndex'")]
        [DataRow(2, "integer 'PhaseIndex'")]
        [DataRow(1.0, "integer 'PhaseIndex'")]
        public void BuildPropertyRejectsInvalidPhaseIndex(object phaseIndex, string expectedMessage)
        {
            var original = CreateProperty();
            var table = adapter.CreateTable(original);
            table.Columns[2].ExtendedProperties[PhaseTemperatureTableAdapter.PhaseIndexKey] = phaseIndex;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, expectedMessage);
        }

        [TestMethod]
        public void BuildPropertyRejectsMissingPhaseIndex()
        {
            var original = CreateProperty();
            var table = adapter.CreateTable(original);
            table.Columns[2].ExtendedProperties.Remove(PhaseTemperatureTableAdapter.PhaseIndexKey);

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "integer 'PhaseIndex'");
        }

        [TestMethod]
        public void BuildPropertyDerivesPhaseCountFromValueColumns()
        {
            var original = CreateProperty();
            var table = adapter.CreateTable(original);
            table.Columns.RemoveAt(2);

            var replacement = adapter.BuildProperty(table);
            var state = new TestMetallState(400.0, 1.0);

            Assert.AreEqual(1, replacement.PhaseCount);
            Assert.AreEqual(20.0, replacement.Evaluate(state));
        }

        [TestMethod]
        public void BuildPropertyRejectsTableWithoutPhaseColumns()
        {
            var table = new DataTable();
            table.Columns.Add(TemperatureTable2DAdapter.TemperatureColumn, typeof(double));
            table.Rows.Add(300.0);
            table.Rows.Add(500.0);

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, "at least one phase column");
        }

        [TestMethod]
        public void BuildPropertyRejectsEmptyPhaseValue()
        {
            var original = CreateProperty();
            var table = adapter.CreateTable(original);
            var column = table.Columns[2];
            table.Rows[1][column] = DBNull.Value;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table));
            StringAssert.Contains(exception.Message, $"Row 2, column '{column.ColumnName}'");
        }

        private TemperaturePhaseTableProperty CreateProperty()
        {
            var temperatures = new[] { 300.0, 500.0, 700.0 };
            var values = new[,] { { 10.0, 20.0 }, { 30.0, 60.0 }, { 50.0, 100.0 } };
            return new TemperaturePhaseTableProperty(temperatures, values);
        }
    }
}
