using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Models
{
    public enum HardeningLawKind
    {
        Linear,
        Exponential
    }

    public sealed class PlasticityModel
    {
        private readonly SolidMechanicalProperties _properties;
        private HardeningLawKind? _hardeningLaw;

        public HardeningLawKind? HardeningLaw
        {
            get => _hardeningLaw;
            set
            {
                if (value is not null)
                {
                    if (value is not (HardeningLawKind.Linear or HardeningLawKind.Exponential))
                        throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown hardening law.");

                    if (_properties.YieldStrength is null)
                        throw new ArgumentException("The hardening law requires YieldStrength.", nameof(value));

                    if (_properties.TensileStrength is null || _properties.HardeningCoefficient is null)
                        throw new ArgumentException("The hardening law requires TensileStrength and HardeningCoefficient.", nameof(value));
                }

                _hardeningLaw = value;
            }
        }

        /// <summary>
        /// Связывает расчёт упрочнения с механическими свойствами фазы.
        /// </summary>
        public PlasticityModel(SolidMechanicalProperties properties)
        {
            _properties = properties ?? throw new ArgumentNullException(nameof(properties));
        }

        /// <summary>
        /// Возвращает добавку к начальному пределу текучести.
        /// </summary>
        public double EvaluateHardening(in MechanicalSolidMaterialState state)
        {
            var law = _hardeningLaw;
            var coefficientProperty = _properties.HardeningCoefficient;
            if (law is null)
            {
                if (coefficientProperty is not null)
                    throw new InvalidOperationException("Select a hardening law before evaluating hardening.");

                return 0.0;
            }

            var yieldProperty = _properties.YieldStrength;
            var tensileProperty = _properties.TensileStrength;
            if (yieldProperty is null || tensileProperty is null || coefficientProperty is null)
                throw new InvalidOperationException("The hardening law requires YieldStrength, TensileStrength, and HardeningCoefficient.");

            ArgumentNullException.ThrowIfNull(state);
            var yieldStrength = yieldProperty.Evaluate(state);
            var coefficient = coefficientProperty.Evaluate(state);
            var tensileStrength = tensileProperty.Evaluate(state);
            var plasticStrain = state.CumulativePlasticStrain;
            var maxStressIncrement = tensileStrength - yieldStrength;

            // Для экспоненциального закона коэффициент задаётся в обратных единицах деформации.
            if (law == HardeningLawKind.Exponential)
                return maxStressIncrement * (1.0 - Math.Exp(-coefficient * plasticStrain));

            // Для линейного закона коэффициент задаётся в единицах деформации на единицу напряжения.
            var maxPlasticStrain = maxStressIncrement * coefficient;
            if (maxPlasticStrain == 0.0)
                throw new InvalidOperationException("Linear hardening requires a nonzero maximum equivalent plastic strain.");

            return maxStressIncrement * plasticStrain / maxPlasticStrain;
        }
    }
}
