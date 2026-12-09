using MaterialDB.Core;
using MaterialDB.Interfaces;
using MaterialDB.MaterialProperties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MaterialDB.MaterialData.Settings;
using MaterialDB.State;

namespace MaterialDB.Models
{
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

    /// <summary>
    /// Задаёт плотность фазы флюида по температуре и давлению.
    /// </summary>
    public sealed class TemperaturePressureDensity : IMaterialProperty<FluidMaterialState>, ITemperatureTable2DSource<FluidMaterialState>
    {
        private readonly Table2D _table;

        Table2D ITemperatureTable2DSource<FluidMaterialState>.Table => _table;

        /// <summary>
        /// Задаёт температурные строки, столбцы давления и значения плотности в узлах.
        /// </summary>
        public TemperaturePressureDensity(double[] temperatures, double[] pressures, double[,] densities)
        {
            _table = new Table2D(temperatures, pressures, densities, "pressure", nameof(pressures), nameof(densities), minimumAxisValue: 0.0);
        }

        /// <summary>
        /// Интерполирует плотность по температуре и давлению текущего состояния.
        /// </summary>
        public double Evaluate(in FluidMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            return _table.Evaluate(state.Temperature, state.Pressure, nameof(state));
        }
    }
}
