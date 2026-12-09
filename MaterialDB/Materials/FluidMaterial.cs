using MaterialDB.MaterialData;
using MaterialDB.Models;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public class FluidMaterial : Material<FluidMaterialState>
    {
        public double ReferencePressure { get; init; } = 1.0;

        /// <summary>
        /// Вычисляет теплопроводность смеси арифметическим усреднением по объёмным долям фаз.
        /// </summary>
        public double GetThermalConductivity(in FluidMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var result = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not FluidMaterialPhase phase)
                    throw new InvalidOperationException("A fluid material must contain fluid phases.");

                var conductivity = phase.ThermalConductivity.Evaluate(in state);
                if (!double.IsFinite(conductivity) || conductivity < 0.0)
                    throw new InvalidOperationException("Phase thermal conductivity must be finite and nonnegative.");

                result += fraction * conductivity;
            }

            if (!double.IsFinite(result))
                throw new InvalidOperationException("The effective thermal conductivity must be finite.");

            return result;
        }

        /// <summary>
        /// Задаёт фазы, переходы и химический состав флюида.
        /// </summary>
        public FluidMaterial(string name, IEnumerable<FluidMaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, IEnumerable<PhaseReaction>? phaseTransitions = null)
            : base(name, phases, chemicalComposition, phaseTransitions)
        {
        }
    }
}
