using MaterialDB.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MaterialDB.MaterialData.Settings;

namespace MaterialDB.Properties
{
    // 4. Двумерная таблица с билинейной интерполяцией от (T, P)
    public sealed class GasTable2DProperty : IMaterialProperty<FluidMaterialState>, ITemperatureTable2DSource<FluidMaterialState>
    {
        private readonly TemperatureTable2DProperty<FluidMaterialState> _table;

        TemperatureTable2DProperty<FluidMaterialState> ITemperatureTable2DSource<FluidMaterialState>.Table => _table;

        /// <summary>
        /// Строки таблицы соответствуют температурам, столбцы — давлениям.
        /// </summary>
        public GasTable2DProperty(double[] temperatures, double[] pressures, double[,] values)
        {
            _table = new TemperatureTable2DProperty<FluidMaterialState>(temperatures, pressures, values, "pressure", nameof(pressures), nameof(values));
        }

        /// <summary>
        /// Интерполирует свойство по температуре и давлению внутри таблицы.
        /// </summary>
        public double Evaluate(in FluidMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            return _table.Evaluate(in state, state.Pressure);
        }
    }

    // 3. Строго типизированные модели — привязаны только к своему состоянию
    public sealed class IdealGasDensity : IMaterialProperty<FluidMaterialState>
    {
        private readonly double _rSpecific;
        public string Name => "Density";

        public IdealGasDensity(double molarMass) => _rSpecific = 8.314462618 / molarMass;

        public double Evaluate(in FluidMaterialState state) => state.Pressure / (_rSpecific * state.Temperature);
    }

    public sealed class SutherlandViscosity : IMaterialProperty<FluidMaterialState>
    {
        private readonly SutherlandCoefficients _coefficients;

        public SutherlandViscosity(SutherlandCoefficients coefficients)
        {
            ArgumentNullException.ThrowIfNull(coefficients);

            if (!double.IsFinite(coefficients.Mu0) || coefficients.Mu0 <= 0.0 ||
                !double.IsFinite(coefficients.T0) || coefficients.T0 <= 0.0 ||
                !double.IsFinite(coefficients.S) || coefficients.S <= 0.0)
                throw new ArgumentException("Sutherland coefficients Mu0, T0, and S must be finite and positive.", nameof(coefficients));

            _coefficients = coefficients;
        }

        /// <summary>
        /// Вычисляет динамическую вязкость в МПа·с по абсолютной температуре в кельвинах.
        /// </summary>
        public double Evaluate(in FluidMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            var temperature = state.Temperature;
            if (!double.IsFinite(temperature) || temperature <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(state), temperature, "Absolute temperature must be finite and positive.");

            var temperatureFactor = Math.Pow(temperature / _coefficients.T0, 1.5);
            var sutherlandFactor = (_coefficients.T0 + _coefficients.S) / (temperature + _coefficients.S);
            return _coefficients.Mu0 * temperatureFactor * sutherlandFactor;
        }
    }
}
