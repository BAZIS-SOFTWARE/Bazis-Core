using MaterialDB.Core;

namespace MaterialDB.Properties
{
    public sealed class LiquidViscosityTableProperty : IMaterialProperty<FluidMaterialState>, ITemperatureTable2DSource<FluidMaterialState>
    {
        private readonly TemperatureTable2DProperty<FluidMaterialState> _table;

        TemperatureTable2DProperty<FluidMaterialState> ITemperatureTable2DSource<FluidMaterialState>.Table => _table;

        /// <summary>
        /// Строки таблицы соответствуют температурам, столбцы — скоростям сдвига.
        /// </summary>
        public LiquidViscosityTableProperty(double[] temperatures, double[] shearRates, double[,] viscosities)
        {
            _table = new TemperatureTable2DProperty<FluidMaterialState>(temperatures, shearRates, viscosities, "shear rate", nameof(shearRates), nameof(viscosities), minimumAxisValue: 0.0);
        }

        /// <summary>
        /// Интерполирует динамическую вязкость по температуре и скорости сдвига внутри таблицы.
        /// </summary>
        public double Evaluate(in FluidMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            if (state.ShearRate is not double shearRate)
                throw new ArgumentException("A shear rate is required to evaluate liquid viscosity.", nameof(state));

            return _table.Evaluate(in state, shearRate);
        }
    }
}
