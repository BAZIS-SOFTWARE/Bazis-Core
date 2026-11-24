using MaterialDB.Core;

namespace MaterialDB.Properties
{
    internal abstract class PlasticityModel
    {
        public PhaseTemperatureTableProperty YieldStrength { get; }

        protected PlasticityModel(PhaseTemperatureTableProperty yieldStrength)
        {
            YieldStrength = yieldStrength ?? throw new ArgumentNullException(nameof(yieldStrength));
        }

        /// <summary>
        /// Возвращает добавку к начальному пределу текучести.
        /// </summary>
        public abstract double EvaluateHardening(in MetallMaterialState state);
    }

    internal sealed class IdealPlasticityModel : PlasticityModel
    {
        public IdealPlasticityModel(PhaseTemperatureTableProperty yieldStrength)
            : base(yieldStrength)
        {
        }

        public override double EvaluateHardening(in MetallMaterialState state) => 0.0;
    }

    internal abstract class HardeningModel : PlasticityModel
    {
        public IMaterialProperty<MetallMaterialState> HardeningCoefficient { get; }
        public IMaterialProperty<MetallMaterialState> TensileStrength { get; }

        protected HardeningModel(PhaseTemperatureTableProperty yieldStrength, IMaterialProperty<MetallMaterialState> hardeningCoefficient, IMaterialProperty<MetallMaterialState> tensileStrength)
            : base(yieldStrength)
        {
            HardeningCoefficient = hardeningCoefficient ?? throw new ArgumentNullException(nameof(hardeningCoefficient));
            TensileStrength = tensileStrength ?? throw new ArgumentNullException(nameof(tensileStrength));
        }

        public sealed override double EvaluateHardening(in MetallMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            var yield = YieldStrength.Evaluate(in state);
            var slope = HardeningCoefficient.Evaluate(in state);
            var tensile = TensileStrength.Evaluate(in state);

            return CalculateHardening(yield, slope, tensile, state.EquivalentPlasticStrain);
        }

        protected abstract double CalculateHardening(double yield, double slope, double tensile, double eqEp);
    }

    internal sealed class LinearHardeningModel : HardeningModel
    {
        public LinearHardeningModel(PhaseTemperatureTableProperty yieldStrength, IMaterialProperty<MetallMaterialState> hardeningCoefficient, IMaterialProperty<MetallMaterialState> tensileStrength)
            : base(yieldStrength, hardeningCoefficient, tensileStrength)
        {
        }

        /// <summary>
        /// Коэффициент упрочнения slope задаётся в единицах деформации на единицу напряжения.
        /// </summary>
        protected override double CalculateHardening(double yield, double slope, double tensile, double eqEp)
        {
            var maxEqStress = tensile - yield;
            var maxEqStrain = maxEqStress * slope;
            if (maxEqStrain == 0.0)
                throw new InvalidOperationException("Linear hardening requires a nonzero maximum equivalent plastic strain.");

            return maxEqStress * eqEp / maxEqStrain;
        }
    }

    internal sealed class ExponentialHardeningModel : HardeningModel
    {
        public ExponentialHardeningModel(PhaseTemperatureTableProperty yieldStrength, IMaterialProperty<MetallMaterialState> hardeningCoefficient, IMaterialProperty<MetallMaterialState> tensileStrength)
            : base(yieldStrength, hardeningCoefficient, tensileStrength)
        {
        }

        /// <summary>
        /// Коэффициент упрочнения slope задаётся в обратных единицах деформации.
        /// </summary>
        protected override double CalculateHardening(double yield, double slope, double tensile, double eqEp)
        {
            return (tensile - yield) * (1.0 - Math.Exp(-slope * eqEp));
        }
    }
}
