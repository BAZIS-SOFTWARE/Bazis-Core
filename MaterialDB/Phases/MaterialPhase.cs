using MaterialDB.Interfaces;
using MaterialDB.MaterialProperties;
using MaterialDB.Models;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    /// <summary>
    /// Описывает фазу материала и её начальную объёмную долю.
    /// </summary>
    public abstract class MaterialPhase
    {
        internal const double FractionSumTolerance = 1e-6;

        public string Name { get; }
        public double InitialFraction { get; }
        public abstract bool IsCompressible { get; }

        /// <summary>
        /// Задаёт имя фазы и проверяет её начальную объёмную долю.
        /// </summary>
        protected MaterialPhase(string name, double initialFraction)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (!double.IsFinite(initialFraction) || initialFraction < 0.0 || initialFraction > 1.0)
                throw new ArgumentOutOfRangeException(nameof(initialFraction), "The initial fraction must be finite and between zero and one.");

            Name = name;
            InitialFraction = initialFraction;
        }
    }

    /// <summary>
    /// Задаёт теплофизические свойства, общие для твёрдых фаз и фаз флюида.
    /// </summary>
    public abstract class MaterialPhase<TState> : MaterialPhase where TState : PhaseMaterialState
    {
        public IMaterialProperty<TState> Density { get; }
        public IMaterialProperty<TState> SpecificHeat { get; }
        public sealed override bool IsCompressible { get; }

        /// <summary>
        /// Задаёт плотность и удельную теплоёмкость фазы и определяет сжимаемость по модели плотности.
        /// </summary>
        protected MaterialPhase(string name, IMaterialProperty<TState> density, IMaterialProperty<TState> specificHeat, double initialFraction)
            : base(name, initialFraction)
        {
            Density = density ?? throw new ArgumentNullException(nameof(density));
            SpecificHeat = specificHeat ?? throw new ArgumentNullException(nameof(specificHeat));
            IsCompressible = density is IdealGasDensity or TemperaturePressureDensity;
            if (density is ITemperatureTable2DSource<TState> && !IsCompressible)
                throw new ArgumentException("A two-dimensional density table must use the temperature-pressure density model.", nameof(density));
        }
    }
}
