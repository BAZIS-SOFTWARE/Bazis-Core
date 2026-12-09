using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public enum PlasticityMode
    {
        None,
        Ideal,
        Hardening
    }

    /// <summary>
    /// Содержит теплофизические и механические свойства структурной фазы твёрдого тела.
    /// </summary>
    public sealed class SolidMaterialPhase : MaterialPhase<PhaseMaterialState>
    {
        public OrthotropicProperty<PhaseMaterialState> ThermalConductivity { get; }
        public SolidMechanicalProperties MechanicalProperties { get; }

        public PlasticityMode IsPlasticity
        {
            get
            {
                if (MechanicalProperties.YieldStrength is null)
                    return PlasticityMode.None;

                return MechanicalProperties.TensileStrength is not null && MechanicalProperties.HardeningCoefficient is not null
                    ? PlasticityMode.Hardening
                    : PlasticityMode.Ideal;
            }
            set
            {
                switch (value)
                {
                    case PlasticityMode.None:
                        MechanicalProperties.SetPlasticity(null);
                        break;
                    case PlasticityMode.Ideal when MechanicalProperties.YieldStrength is not null:
                        MechanicalProperties.SetPlasticity(MechanicalProperties.YieldStrength);
                        break;
                    case PlasticityMode.Hardening when IsPlasticity == PlasticityMode.Hardening:
                        return;
                    case PlasticityMode.Ideal:
                    case PlasticityMode.Hardening:
                        throw new InvalidOperationException("Supply the required properties through SetPlasticity.");
                    default:
                        throw new ArgumentOutOfRangeException(nameof(value));
                }
            }
        }

        /// <summary>
        /// Задаёт свойства отдельной фазы и её начальную объёмную долю.
        /// </summary>
        public SolidMaterialPhase(string name, IMaterialProperty<PhaseMaterialState> density, IMaterialProperty<PhaseMaterialState> specificHeat, OrthotropicProperty<PhaseMaterialState> thermalConductivity, SolidMechanicalProperties mechanicalProperties, double initialFraction = 1.0)
            : base(name, density, specificHeat, initialFraction)
        {
            ThermalConductivity = thermalConductivity ?? throw new ArgumentNullException(nameof(thermalConductivity));
            MechanicalProperties = mechanicalProperties ?? throw new ArgumentNullException(nameof(mechanicalProperties));
        }
    }
}
