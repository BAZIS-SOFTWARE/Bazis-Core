using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    internal abstract class SolidMechanicalProperties
    {
    }

    internal class ElasticSolidMechanicalProperties : SolidMechanicalProperties
    {
        public OrthotropicProperty<PhaseMaterialState> YoungModulus { get; }
        public IMaterialProperty<PhaseMaterialState> PoissonRatio { get; }
        public OrthotropicProperty<PhaseMaterialState> ThermalExpansion { get; }

        /// <summary>
        /// Задаёт модуль Юнга и ТКЛР по главным осям и скалярный коэффициент Пуассона.
        /// </summary>
        public ElasticSolidMechanicalProperties(OrthotropicProperty<PhaseMaterialState> youngModulus, IMaterialProperty<PhaseMaterialState> poissonRatio, OrthotropicProperty<PhaseMaterialState> thermalExpansion)
        {
            YoungModulus = youngModulus ?? throw new ArgumentNullException(nameof(youngModulus));
            PoissonRatio = poissonRatio ?? throw new ArgumentNullException(nameof(poissonRatio));
            ThermalExpansion = thermalExpansion ?? throw new ArgumentNullException(nameof(thermalExpansion));
        }
    }

    internal sealed class ElastoPlasticSolidMechanicalProperties : ElasticSolidMechanicalProperties
    {
        public PlasticityModel Plasticity { get; }

        /// <summary>
        /// Задаёт упругие свойства и создаёт модель идеальной пластичности по таблице предела текучести.
        /// </summary>
        public ElastoPlasticSolidMechanicalProperties(OrthotropicProperty<PhaseMaterialState> youngModulus, IMaterialProperty<PhaseMaterialState> poissonRatio, OrthotropicProperty<PhaseMaterialState> thermalExpansion, TemperaturePhaseTableProperty yieldStrength)
            : this(youngModulus, poissonRatio, thermalExpansion, new IdealPlasticityModel(yieldStrength))
        {
        }

        /// <summary>
        /// Задаёт упругие свойства и использует переданную модель пластичности.
        /// </summary>
        public ElastoPlasticSolidMechanicalProperties(OrthotropicProperty<PhaseMaterialState> youngModulus, IMaterialProperty<PhaseMaterialState> poissonRatio, OrthotropicProperty<PhaseMaterialState> thermalExpansion, PlasticityModel plasticity)
            : base(youngModulus, poissonRatio, thermalExpansion)
        {
            Plasticity = plasticity ?? throw new ArgumentNullException(nameof(plasticity));
        }
    }
}
