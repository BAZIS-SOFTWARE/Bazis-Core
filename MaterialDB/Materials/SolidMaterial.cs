using System;
using MaterialDB.MaterialData;
using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    internal class SolidMaterial : Material<PhaseMaterialState>
    {
        public OrthotropicProperty<PhaseMaterialState> ThermalConductivity { get; }
        public SolidMechanicalProperties MechanicalProperties { get; }
        public IReadOnlyList<PhaseDefinition> Phases { get; }
        public IReadOnlyList<MetallurgyReaction> Reactions { get; }
        public HardnessModel? HardnessModel { get; private set; }

        public bool UseHardnessModel
        {
            get => HardnessModel is not null;
            set
            {
                if (value)
                    HardnessModel ??= new HardnessModel(ChemicalComposition, Phases.Count);
                else
                    HardnessModel = null;
            }
        }

        /// <summary>
        /// Задаёт свойства, реакции, химический и фазовый состав твёрдого материала.
        /// По умолчанию материал содержит одну фазу, а модель твердости выключена.
        /// </summary>
        public SolidMaterial(string name, IMaterialProperty<PhaseMaterialState> density, IMaterialProperty<PhaseMaterialState> specificHeat, OrthotropicProperty<PhaseMaterialState> thermalConductivity, SolidMechanicalProperties mechanicalProperties, IEnumerable<MetallurgyReaction>? reactions = null, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, bool useHardnessModel = false, PhaseData? phases = null)
            : base(name, density, specificHeat, chemicalComposition)
        {
            ThermalConductivity = thermalConductivity ?? throw new ArgumentNullException(nameof(thermalConductivity));
            MechanicalProperties = mechanicalProperties ?? throw new ArgumentNullException(nameof(mechanicalProperties));

            var phaseDefinitions = new PhaseDefinition[phases?.Count ?? 1];
            if (phases is null)
            {
                phaseDefinitions[0] = new PhaseDefinition("phase", 1.0);
            }
            else
            {
                if (phaseDefinitions.Length == 0)
                    throw new ArgumentException("The material must contain at least one phase.", nameof(phases));

                var phaseNames = new HashSet<string>(StringComparer.Ordinal);
                var totalFraction = 0.0;
                for (var i = 0; i < phaseDefinitions.Length; i++)
                {
                    var phase = phases[i];
                    if (phase is null || string.IsNullOrWhiteSpace(phase.Name) || !phaseNames.Add(phase.Name))
                        throw new ArgumentException("Phase names must be nonempty and unique.", nameof(phases));

                    var fraction = phase.Value;
                    if (!float.IsFinite(fraction) || fraction < 0.0f || fraction > 1.0f)
                        throw new ArgumentException("Initial mass fractions must be finite and between zero and one.", nameof(phases));

                    phaseDefinitions[i] = new PhaseDefinition(phase.Name, fraction);
                    totalFraction += fraction;
                }

                if (Math.Abs(totalFraction - 1.0) > PhaseDefinition.FractionSumTolerance)
                    throw new ArgumentException("Initial mass fractions must sum to one within 1e-6.", nameof(phases));
            }

            Phases = Array.AsReadOnly(phaseDefinitions);

            var reactionArray = reactions?.ToArray() ?? Array.Empty<MetallurgyReaction>();
            if (Array.IndexOf(reactionArray, null) >= 0)
                throw new ArgumentException("The reaction collection must not contain null entries.", nameof(reactions));

            Reactions = Array.AsReadOnly(reactionArray);

            UseHardnessModel = useHardnessModel;
        }

        /// <summary>
        /// Пересчитывает включённую модель твердости, сохраняя назначения фаз.
        /// </summary>
        private protected override void RebuildChemicalModels(IReadOnlyDictionary<ChemElement, float> chemicalComposition)
        {
            var currentModel = HardnessModel;
            if (currentModel is null)
                return;

            var phaseIndices = currentModel.PhaseIndices;
            var updatedModel = new HardnessModel(chemicalComposition, Phases.Count);
            updatedModel.Configure(phaseIndices);
            HardnessModel = updatedModel;
        }
    }
}
