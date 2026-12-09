using System.Data;
using MaterialDB.Interfaces;
using MaterialDB.IO;
using MaterialDB.MaterialProperties;
using MaterialDB.Models;
using MaterialDB.State;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestTemperatureTable2DAdapter
    {
        private readonly TemperatureTable2DAdapter adapter = new();
        private readonly Func<double[], double[], double[,], Tabled2DProperty<FluidMaterialState>> createGasProperty =
            (temperatures, pressures, values) => new Tabled2DProperty<FluidMaterialState>(temperatures, pressures, values, "pressure", materialState => materialState.Pressure);
        private readonly Func<double[], double[], double[,], Tabled2DProperty<FluidMaterialState>> createLiquidViscosityProperty =
            (temperatures, shearRates, values) => new Tabled2DProperty<FluidMaterialState>(temperatures, shearRates, values, "shear rate", materialState => materialState.ShearRate, minimumAxisValue: 0.0);

        [TestMethod]
        [DataRow(20.0, 3.0, 0.0, 6.0)]
        [DataRow(30.0, 2.0, 1.0, 6.0)]
        [DataRow(40.0, 1.0, 3.0, 4.0)]
        public void RebuiltDensityTableUsesPressureAsTheSecondCoordinate(double temperature, double pressure, double shearRate, double expected)
        {
            var values = new[,] { { 2.0, 6.0 }, { 4.0, 12.0 } };
            var original = new TemperaturePressureDensity([20.0, 40.0], [1.0, 3.0], values);
            var editableTable = adapter.CreateTable(original);
            var density = adapter.BuildProperty(editableTable, (temperatures, pressures, densities) => new TemperaturePressureDensity(temperatures, pressures, densities));
            var state = new FluidMaterialState { Temperature = temperature, Pressure = pressure, ShearRate = shearRate };

            Assert.AreEqual(expected, density.Evaluate(in state), 1e-12);
        }

        [TestMethod]
        public void SetPropertyTableValueUpdatesExistingTwoDimensionalNode()
        {
            var values = new[,] { { 1.0, 2.0 }, { 3.0, 5.0 } };
            var property = createGasProperty([300.0, 400.0], [100.0, 200.0], values);
            var node = new FluidMaterialState { Temperature = 400.0, Pressure = 200.0 };
            var midpoint = new FluidMaterialState { Temperature = 350.0, Pressure = 150.0 };

            property.SetPropertyTableValue(400.0, 200.0, 9.0);
            var editableTable = adapter.CreateTable(property);

            Assert.AreEqual(9.0, property.GetPropertyTableValue(400.0, 200.0));
            Assert.AreEqual(3.0, property.GetPropertyTableValue(400.0, 100.0));
            Assert.AreEqual(9.0, property.Evaluate(node));
            Assert.AreEqual(3.75, property.Evaluate(midpoint));
            Assert.AreEqual(9.0, editableTable.Rows[1].Field<double>(2));
        }

        [TestMethod]
        [DataRow(350.0, 200.0, "temperature")]
        [DataRow(400.0, 150.0, "secondCoordinate")]
        [DataRow(400.0, double.PositiveInfinity, "secondCoordinate")]
        public void GetPropertyTableValueRejectsCoordinatesOutsideTwoDimensionalNodes(double temperature, double pressure, string parameter)
        {
            var values = new[,] { { 1.0, 2.0 }, { 3.0, 5.0 } };
            var property = createGasProperty([300.0, 400.0], [100.0, 200.0], values);

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => property.GetPropertyTableValue(temperature, pressure));

            Assert.AreEqual(parameter, exception.ParamName);
        }

        [TestMethod]
        [DataRow(350.0, 200.0, 9.0, "temperature")]
        [DataRow(400.0, 150.0, 9.0, "secondCoordinate")]
        [DataRow(400.0, 200.0, double.PositiveInfinity, "value")]
        public void InvalidTwoDimensionalNodeEditKeepsExistingValue(double temperature, double pressure, double value, string parameter)
        {
            var values = new[,] { { 1.0, 2.0 }, { 3.0, 5.0 } };
            var property = createGasProperty([300.0, 400.0], [100.0, 200.0], values);
            var node = new FluidMaterialState { Temperature = 400.0, Pressure = 200.0 };

            var exception = Assert.ThrowsException<ArgumentOutOfRangeException>(() => property.SetPropertyTableValue(temperature, pressure, value));

            Assert.AreEqual(parameter, exception.ParamName);
            Assert.AreEqual(5.0, property.Evaluate(node));
        }

        [TestMethod]
        public void CreateTableAcceptsBothCoordinatesThroughSharedInterface()
        {
            var temperatures = new[] { 300.0, 400.0 };
            var pressures = new[] { 100.0, 200.0 };
            var shearRates = new[] { 0.0, 10.0 };
            var values = new[,] { { 1.0, 2.0 }, { 3.0, 5.0 } };
            var gas = new Tabled2DProperty<FluidMaterialState>(temperatures, pressures, values, "pressure", materialState => materialState.Pressure);
            var liquid = new Tabled2DProperty<FluidMaterialState>(temperatures, shearRates, values, "shear rate", materialState => materialState.ShearRate, minimumAxisValue: 0.0);
            var sources = new ITemperatureTable2DSource<FluidMaterialState>[] { gas, liquid };

            var gasTable = adapter.CreateTable(sources[0]);
            var liquidTable = adapter.CreateTable(sources[1]);

            Assert.AreEqual(100.0, gasTable.Columns[1].ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey]);
            Assert.AreEqual(0.0, liquidTable.Columns[1].ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey]);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void GasPropertyRoundTripPreservesPressureColumnMapping(bool moveTemperatureColumn)
        {
            var temperatures = new[] { 300.0, 400.0 };
            var pressures = new[] { 100.0, 200.0, 400.0 };
            var values = new[,] { { 1.0, 2.0, 4.0 }, { 3.0, 5.0, 9.0 } };
            var original = new Tabled2DProperty<FluidMaterialState>(temperatures, pressures, values, "pressure", materialState => materialState.Pressure);
            var table = adapter.CreateTable(original);
            var temperatureColumn = table.Columns[TemperatureTable2DAdapter.TemperatureColumn]!;
            var pressureColumn = table.Columns[2];

            Assert.AreEqual(2, table.Rows.Count);
            Assert.AreEqual(4, table.Columns.Count);
            Assert.AreEqual(200.0, pressureColumn.ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey]);
            Assert.AreEqual(400.0, table.Rows[1].Field<double>(temperatureColumn));
            Assert.AreEqual(5.0, table.Rows[1].Field<double>(pressureColumn));

            if (moveTemperatureColumn)
                temperatureColumn.SetOrdinal(2);

            table.Rows[1][pressureColumn] = 7.0;
            var replacement = adapter.BuildProperty(table, createGasProperty);
            table.Rows[1][pressureColumn] = 11.0;

            var state = new FluidMaterialState { Temperature = 350.0, Pressure = 300.0 };
            Assert.AreEqual(5.0, original.Evaluate(state));
            Assert.AreEqual(5.5, replacement.Evaluate(state));
        }

        [TestMethod]
        public void LiquidViscosityUsesEditedShearRate()
        {
            var temperatures = new[] { 300.0, 400.0 };
            var shearRates = new[] { 0.0, 10.0 };
            var values = new[,] { { 1.0, 3.0 }, { 3.0, 7.0 } };
            var original = new Tabled2DProperty<FluidMaterialState>(temperatures, shearRates, values, "shear rate", materialState => materialState.ShearRate, minimumAxisValue: 0.0);
            var table = adapter.CreateTable(original);
            var shearRateColumn = table.Columns[2];

            Assert.AreEqual(10.0, shearRateColumn.ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey]);
            shearRateColumn.Caption = "Скорость сдвига";
            shearRateColumn.ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey] = 20.0;
            var replacement = adapter.BuildProperty(table, createLiquidViscosityProperty);

            var state = new FluidMaterialState { Temperature = 350.0, ShearRate = 10.0 };
            Assert.AreEqual(5.0, original.Evaluate(state));
            Assert.AreEqual(3.5, replacement.Evaluate(state));
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void BuildPropertyRejectsEmptyCell(bool isTemperature)
        {
            var table = CreateGasTable();
            var column = isTemperature ? table.Columns[0] : table.Columns[1];
            table.Rows[1][column] = DBNull.Value;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table, createGasProperty));
            StringAssert.Contains(exception.Message, "Row 2");
        }

        [TestMethod]
        public void BuildPropertyRejectsMissingAxisCoordinate()
        {
            var table = CreateGasTable();
            var column = table.Columns[1];
            column.ExtendedProperties.Remove(TemperatureTable2DAdapter.AxisValueKey);

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table, createGasProperty));
            StringAssert.Contains(exception.Message, column.ColumnName);
        }

        [TestMethod]
        [DataRow(100.0)]
        [DataRow(50.0)]
        public void BuildPropertyRejectsUnorderedPressures(double secondPressure)
        {
            var table = CreateGasTable();
            table.Columns[2].ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey] = secondPressure;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table, createGasProperty));
            StringAssert.Contains(exception.Message, "strictly increasing");
        }

        [TestMethod]
        public void BuildPropertyRejectsNegativeShearRate()
        {
            var temperatures = new[] { 300.0, 400.0 };
            var shearRates = new[] { 0.0, 10.0 };
            var values = new[,] { { 1.0, 3.0 }, { 3.0, 7.0 } };
            var original = new Tabled2DProperty<FluidMaterialState>(temperatures, shearRates, values, "shear rate", materialState => materialState.ShearRate, minimumAxisValue: 0.0);
            var table = adapter.CreateTable(original);
            table.Columns[1].ExtendedProperties[TemperatureTable2DAdapter.AxisValueKey] = -1.0;

            var exception = Assert.ThrowsException<ArgumentException>(() => adapter.BuildProperty(table, createLiquidViscosityProperty));
            Assert.AreEqual("secondAxis", exception.ParamName);
        }

        [TestMethod]
        public void BuildPropertyRejectsNullFactory()
        {
            var table = CreateGasTable();

            var exception = Assert.ThrowsException<ArgumentNullException>(() => adapter.BuildProperty<Tabled2DProperty<FluidMaterialState>>(table, null!));
            Assert.AreEqual("createProperty", exception.ParamName);
        }

        private DataTable CreateGasTable()
        {
            var temperatures = new[] { 300.0, 400.0 };
            var pressures = new[] { 100.0, 200.0 };
            var values = new[,] { { 1.0, 2.0 }, { 3.0, 5.0 } };
            var property = new Tabled2DProperty<FluidMaterialState>(temperatures, pressures, values, "pressure", materialState => materialState.Pressure);
            return adapter.CreateTable(property);
        }
    }
}
