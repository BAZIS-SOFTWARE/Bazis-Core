using MaterialDB.Models;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public sealed class SolidMechanicalProperties
    {
        public OrthotropicProperty<PhaseMaterialState> YoungModulus { get; }
        public IMaterialProperty<PhaseMaterialState> PoissonRatio { get; }
        public OrthotropicProperty<PhaseMaterialState> ThermalExpansion { get; }
        public PlasticityModel? Plasticity { get; }

        /// <summary>
        /// Задаёт упругие свойства и при необходимости модель пластичности.
        /// </summary>
        public SolidMechanicalProperties(OrthotropicProperty<PhaseMaterialState> youngModulus, IMaterialProperty<PhaseMaterialState> poissonRatio, OrthotropicProperty<PhaseMaterialState> thermalExpansion, PlasticityModel? plasticity = null)
        {
            YoungModulus = youngModulus ?? throw new ArgumentNullException(nameof(youngModulus));
            PoissonRatio = poissonRatio ?? throw new ArgumentNullException(nameof(poissonRatio));
            ThermalExpansion = thermalExpansion ?? throw new ArgumentNullException(nameof(thermalExpansion));
            Plasticity = plasticity;
        }

        /// <summary>
        /// Задаёт упругие свойства и создаёт модель идеальной пластичности
        /// по свойству предела текучести.
        /// </summary>
        public SolidMechanicalProperties(OrthotropicProperty<PhaseMaterialState> youngModulus, IMaterialProperty<PhaseMaterialState> poissonRatio, OrthotropicProperty<PhaseMaterialState> thermalExpansion, IMaterialProperty<PhaseMaterialState> yieldStrength)
            : this(youngModulus, poissonRatio, thermalExpansion, new IdealPlasticityModel(yieldStrength))
        {
        }
    }
}
