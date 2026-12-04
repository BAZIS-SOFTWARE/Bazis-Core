using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    /// <summary>
    /// Содержит теплофизические и механические свойства структурной фазы твёрдого тела.
    /// </summary>
    public sealed class SolidMaterialPhase : MaterialPhase
    {
        public IMaterialProperty<PhaseMaterialState> Density { get; }
        public IMaterialProperty<PhaseMaterialState> SpecificHeat { get; }
        public OrthotropicProperty<PhaseMaterialState> ThermalConductivity { get; }
        public SolidMechanicalProperties MechanicalProperties { get; }

        /// <summary>
        /// Задаёт свойства отдельной фазы и её начальную объёмную долю.
        /// </summary>
        public SolidMaterialPhase(string name, IMaterialProperty<PhaseMaterialState> density, IMaterialProperty<PhaseMaterialState> specificHeat, OrthotropicProperty<PhaseMaterialState> thermalConductivity, SolidMechanicalProperties mechanicalProperties, double initialFraction = 1.0)
            : base(name, initialFraction)
        {
            Density = density ?? throw new ArgumentNullException(nameof(density));
            SpecificHeat = specificHeat ?? throw new ArgumentNullException(nameof(specificHeat));
            ThermalConductivity = thermalConductivity ?? throw new ArgumentNullException(nameof(thermalConductivity));
            MechanicalProperties = mechanicalProperties ?? throw new ArgumentNullException(nameof(mechanicalProperties));
        }
    }
}
