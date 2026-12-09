using MaterialDB.MaterialData;
using MaterialDB.Models;

namespace MaterialDB.Materials
{
    /// <summary>
    /// Описывает твёрдый материал с температурами солидуса и ликвидуса.
    /// </summary>
    public class MetalicMaterial : SolidMaterial
    {
        public double? SolidusTemperature { get; init; }
        public double? LiquidusTemperature { get; init; }

        /// <summary>
        /// Задаёт пластичные фазы, переходы и химический состав металлического материала.
        /// </summary>
        /// <exception cref="ArgumentException">У одной из фаз отсутствует предел текучести.</exception>
        public MetalicMaterial(string name, IEnumerable<SolidMaterialPhase> phases, IEnumerable<PhaseReaction>? phaseTransitions = null, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null)
            : base(name, phases, phaseTransitions, chemicalComposition)
        {
            foreach (var phase in Phases)
            {
                if (phase is SolidMaterialPhase { IsPlasticity: PlasticityMode.None })
                    throw new ArgumentException($"Phase '{phase.Name}' of metallic material '{Name}' must have a yield strength.", nameof(phases));
            }
        }
    }
}
