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
        /// Задаёт фазы, переходы и химический состав металлического материала.
        /// </summary>
        public MetalicMaterial(string name, IEnumerable<SolidMaterialPhase> phases, IEnumerable<PhaseReaction>? phaseTransitions = null, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null)
            : base(name, phases, phaseTransitions, chemicalComposition)
        {
        }
    }
}
