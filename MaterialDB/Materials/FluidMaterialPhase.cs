using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    /// <summary>
    /// Содержит свойства отдельного вещества или состояния флюида.
    /// </summary>
    public sealed class FluidMaterialPhase : MaterialPhase
    {
        public IMaterialProperty<FluidMaterialState> Density { get; }
        public IMaterialProperty<FluidMaterialState> SpecificHeat { get; }
        public IMaterialProperty<FluidMaterialState> ThermalConductivity { get; }
        public IMaterialProperty<FluidMaterialState> DynamicViscosity { get; }

        /// <summary>
        /// Задаёт свойства фазы флюида и её начальную долю в основании материала.
        /// </summary>
        public FluidMaterialPhase(string name, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity, double initialFraction = 1.0)
            : base(name, initialFraction)
        {
            Density = density ?? throw new ArgumentNullException(nameof(density));
            SpecificHeat = specificHeat ?? throw new ArgumentNullException(nameof(specificHeat));
            ThermalConductivity = thermalConductivity ?? throw new ArgumentNullException(nameof(thermalConductivity));
            DynamicViscosity = dynamicViscosity ?? throw new ArgumentNullException(nameof(dynamicViscosity));
        }

        /// <summary>
        /// Вычисляет кинематическую вязкость фазы по её динамической вязкости и плотности.
        /// </summary>
        public double GetKinematicViscosity(in FluidMaterialState state)
        {
            var viscosity = DynamicViscosity.Evaluate(state);
            var density = Density.Evaluate(state);
            return viscosity / density;
        }
    }
}
