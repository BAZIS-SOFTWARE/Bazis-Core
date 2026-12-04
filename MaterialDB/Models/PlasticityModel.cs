using MaterialDB.MaterialProperties;
using MaterialDB.Core;
using MaterialDB.State;

namespace MaterialDB.Models
{
    public abstract class PlasticityModel
    {
        public IMaterialProperty<PhaseMaterialState> YieldStrength { get; }

        protected PlasticityModel(IMaterialProperty<PhaseMaterialState> yieldStrength)
        {
            YieldStrength = yieldStrength ?? throw new ArgumentNullException(nameof(yieldStrength));
        }

        /// <summary>
        /// Возвращает добавку к начальному пределу текучести.
        /// </summary>
        public abstract double EvaluateHardening(in ElastoplasticSolidMaterialState state);
    }

    internal sealed class IdealPlasticityModel : PlasticityModel
    {
        public IdealPlasticityModel(IMaterialProperty<PhaseMaterialState> yieldStrength)
            : base(yieldStrength)
        {
        }

        public override double EvaluateHardening(in ElastoplasticSolidMaterialState state) => 0.0;
    }

    internal abstract class HardeningModel : PlasticityModel
    {
        public IMaterialProperty<PhaseMaterialState> HardeningCoefficient { get; }
        public IMaterialProperty<PhaseMaterialState> TensileStrength { get; }

        protected HardeningModel(IMaterialProperty<PhaseMaterialState> yieldStrength, IMaterialProperty<PhaseMaterialState> hardeningCoefficient, IMaterialProperty<PhaseMaterialState> tensileStrength)
            : base(yieldStrength)
        {
            HardeningCoefficient = hardeningCoefficient ?? throw new ArgumentNullException(nameof(hardeningCoefficient));
            TensileStrength = tensileStrength ?? throw new ArgumentNullException(nameof(tensileStrength));
        }

        public sealed override double EvaluateHardening(in ElastoplasticSolidMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            var yield = YieldStrength.Evaluate(state);
            var slope = HardeningCoefficient.Evaluate(state);
            var tensile = TensileStrength.Evaluate(state);

            return CalculateHardening(yield, slope, tensile, state.CumulativePlasticStrain);
        }

        protected abstract double CalculateHardening(double yield, double slope, double tensile, double eqEp);
    }

    internal sealed class LinearHardeningModel : HardeningModel
    {
        public LinearHardeningModel(IMaterialProperty<PhaseMaterialState> yieldStrength, IMaterialProperty<PhaseMaterialState> hardeningCoefficient, IMaterialProperty<PhaseMaterialState> tensileStrength)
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
        public ExponentialHardeningModel(IMaterialProperty<PhaseMaterialState> yieldStrength, IMaterialProperty<PhaseMaterialState> hardeningCoefficient, IMaterialProperty<PhaseMaterialState> tensileStrength)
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
