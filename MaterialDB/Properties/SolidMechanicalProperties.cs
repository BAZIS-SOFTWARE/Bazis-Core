using MaterialDB.Core;

namespace MaterialDB.Properties
{
    internal sealed class SolidMechanicalProperties
    {
        public OrthotropicProperty<MetallMaterialState> YoungModulus { get; }
        public IMaterialProperty<MetallMaterialState> PoissonRatio { get; }
        public OrthotropicProperty<MetallMaterialState> ThermalExpansion { get; }
        public PlasticityModel? Plasticity { get; }

        /// <summary>
        /// Задаёт модуль Юнга и ТКЛР по главным осям, скалярный коэффициент Пуассона и необязательную модель пластичности.
        /// </summary>
        public SolidMechanicalProperties(OrthotropicProperty<MetallMaterialState> youngModulus, IMaterialProperty<MetallMaterialState> poissonRatio, OrthotropicProperty<MetallMaterialState> thermalExpansion, PlasticityModel? plasticity = null)
        {
            YoungModulus = youngModulus ?? throw new ArgumentNullException(nameof(youngModulus));
            PoissonRatio = poissonRatio ?? throw new ArgumentNullException(nameof(poissonRatio));
            ThermalExpansion = thermalExpansion ?? throw new ArgumentNullException(nameof(thermalExpansion));
            Plasticity = plasticity;
        }
    }
}
