using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public sealed class SolidMechanicalProperties
    {
        public OrthotropicProperty<PhaseMaterialState> YoungModulus { get; }
        public IMaterialProperty<PhaseMaterialState> PoissonRatio { get; }
        public OrthotropicProperty<PhaseMaterialState> ThermalExpansion { get; }

        public IMaterialProperty<PhaseMaterialState>? YieldStrength { get; private set; }
        public IMaterialProperty<PhaseMaterialState>? TensileStrength { get; private set; }
        public IMaterialProperty<PhaseMaterialState>? HardeningCoefficient { get; private set; }

        /// <summary>
        /// Задаёт упругие свойства и при необходимости предел текучести.
        /// </summary>
        public SolidMechanicalProperties(OrthotropicProperty<PhaseMaterialState> youngModulus, IMaterialProperty<PhaseMaterialState> poissonRatio, OrthotropicProperty<PhaseMaterialState> thermalExpansion, IMaterialProperty<PhaseMaterialState>? yieldStrength = null)
        {
            YoungModulus = youngModulus ?? throw new ArgumentNullException(nameof(youngModulus));
            PoissonRatio = poissonRatio ?? throw new ArgumentNullException(nameof(poissonRatio));
            ThermalExpansion = thermalExpansion ?? throw new ArgumentNullException(nameof(thermalExpansion));
            YieldStrength = yieldStrength;
        }

        /// <summary>
        /// Проверяет и заменяет набор свойств пластичности фазы.
        /// </summary>
        public void SetPlasticity(IMaterialProperty<PhaseMaterialState>? yieldStrength, IMaterialProperty<PhaseMaterialState>? tensileStrength = null, IMaterialProperty<PhaseMaterialState>? hardeningCoefficient = null)
        {
            var hasHardening = tensileStrength is not null || hardeningCoefficient is not null;
            if (hasHardening && (yieldStrength is null || tensileStrength is null || hardeningCoefficient is null))
                throw new ArgumentException("Hardening requires yield strength, tensile strength, and a hardening coefficient.");

            YieldStrength = yieldStrength;
            TensileStrength = tensileStrength;
            HardeningCoefficient = hardeningCoefficient;
        }
    }
}
