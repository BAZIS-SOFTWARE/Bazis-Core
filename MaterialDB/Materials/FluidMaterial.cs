using MaterialDB.MaterialData;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public class FluidMaterial : Material<FluidMaterialState>
    {
        public double ReferencePressure { get; init; } = 1.0;

        /// <summary>
        /// Вычисляет плотность смеси с учётом основания долей фаз.
        /// </summary>
        public override double GetDensity(in FluidMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var sum = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not FluidMaterialPhase phase)
                    throw new InvalidOperationException("A fluid material must contain fluid phases.");

                var density = phase.Density.Evaluate(state);
                if (!double.IsFinite(density) || density <= 0.0)
                    throw new InvalidOperationException("Phase density must be finite and positive.");

                sum += FractionBasis == FractionBasis.Volume ? fraction * density : fraction / density;
            }

            var result = FractionBasis == FractionBasis.Volume ? sum : 1.0 / sum;
            if (!double.IsFinite(result) || result <= 0.0)
                throw new InvalidOperationException("The effective density must be finite and positive.");

            return result;
        }

        /// <summary>
        /// Вычисляет удельную массовую теплоёмкость смеси с учётом основания долей фаз.
        /// </summary>
        public override double GetSpecificHeat(in FluidMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var weightedHeat = 0.0;
            var totalMass = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not FluidMaterialPhase phase)
                    throw new InvalidOperationException("A fluid material must contain fluid phases.");

                var heat = phase.SpecificHeat.Evaluate(state);
                if (!double.IsFinite(heat) || heat < 0.0)
                    throw new InvalidOperationException("Phase specific heat must be finite and nonnegative.");

                var mass = fraction;
                if (FractionBasis == FractionBasis.Volume)
                {
                    var density = phase.Density.Evaluate(state);
                    if (!double.IsFinite(density) || density <= 0.0)
                        throw new InvalidOperationException("Phase density must be finite and positive.");

                    mass *= density;
                }

                weightedHeat += mass * heat;
                totalMass += mass;
            }

            var result = FractionBasis == FractionBasis.Volume ? weightedHeat / totalMass : weightedHeat;
            if (!double.IsFinite(totalMass) || totalMass <= 0.0 || !double.IsFinite(result))
                throw new InvalidOperationException("The effective specific heat must be finite and the mass weight must be finite and positive.");

            return result;
        }

        /// <summary>
        /// Вычисляет теплопроводность смеси арифметическим усреднением по объёмным долям фаз.
        /// </summary>
        public double GetThermalConductivity(in FluidMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var volumeWeightSum = 0.0;
            var weightedConductivity = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not FluidMaterialPhase phase)
                    throw new InvalidOperationException("A fluid material must contain fluid phases.");

                var conductivity = phase.ThermalConductivity.Evaluate(state);
                if (!double.IsFinite(conductivity) || conductivity < 0.0)
                    throw new InvalidOperationException("Phase thermal conductivity must be finite and nonnegative.");

                var phaseVolume = fraction;
                if (FractionBasis == FractionBasis.Mass)
                {
                    var density = phase.Density.Evaluate(state);
                    if (!double.IsFinite(density) || density <= 0.0)
                        throw new InvalidOperationException("Phase density must be finite and positive.");

                    phaseVolume /= density;
                }

                volumeWeightSum += phaseVolume;
                weightedConductivity += phaseVolume * conductivity;
            }

            var result = FractionBasis == FractionBasis.Mass ? weightedConductivity / volumeWeightSum : weightedConductivity;
            if (!double.IsFinite(volumeWeightSum) || volumeWeightSum <= 0.0 || !double.IsFinite(result))
                throw new InvalidOperationException("The effective thermal conductivity must be finite and the volume weight must be finite and positive.");

            return result;
        }

        /// <summary>
        /// Задаёт фазы, химический состав и основание долей флюида. По умолчанию доли объёмные.
        /// </summary>
        public FluidMaterial(string name, IEnumerable<FluidMaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, FractionBasis fractionBasis = FractionBasis.Volume)
            : base(name, phases, chemicalComposition, fractionBasis)
        {
        }
    }
}
