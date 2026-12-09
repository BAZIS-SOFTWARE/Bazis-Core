using MaterialDB.MaterialData;
using MaterialDB.Models;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public class SolidMaterial : Material<PhaseMaterialState>
    {
        /// <summary>
        /// Возвращает теплопроводность вдоль X, Y, Z, усреднённую по объёмным долям фаз.
        /// Главные оси фаз должны совпадать с главными осями материала.
        /// </summary>
        public double[] GetThermalConductivity(in PhaseMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var result = new double[3];
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not SolidMaterialPhase phase)
                    throw new InvalidOperationException("A solid material must contain solid phases.");

                var conductivityX = phase.ThermalConductivity.X.Evaluate(state);
                var conductivityY = phase.ThermalConductivity.Y.Evaluate(state);
                var conductivityZ = phase.ThermalConductivity.Z.Evaluate(state);
                if (!double.IsFinite(conductivityX) || conductivityX < 0.0 ||
                    !double.IsFinite(conductivityY) || conductivityY < 0.0 ||
                    !double.IsFinite(conductivityZ) || conductivityZ < 0.0)
                    throw new InvalidOperationException("Phase thermal conductivity must be finite and nonnegative.");

                result[0] += fraction * conductivityX;
                result[1] += fraction * conductivityY;
                result[2] += fraction * conductivityZ;
            }

            for (var i = 0; i < result.Length; i++)
            {
                if (!double.IsFinite(result[i]))
                    throw new InvalidOperationException("The effective thermal conductivity must be finite.");
            }

            return result;
        }

        /// <summary>
        /// Задаёт структурные фазы, переходы и химический состав твёрдого материала.
        /// </summary>
        public SolidMaterial(string name, IEnumerable<SolidMaterialPhase> phases, IEnumerable<PhaseReaction>? phaseTransitions = null, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null)
            : base(name, phases, chemicalComposition, phaseTransitions)
        {
        }
    }
}
