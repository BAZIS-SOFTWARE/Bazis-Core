using MaterialDB.MaterialData;
using MaterialDB.Models;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public class SolidMaterial : Material<PhaseMaterialState>
    {
        public IReadOnlyList<MetallurgyReaction> Reactions { get; }
        public IReadOnlyList<string> MetallurgicalProcessNames { get; internal init; }
        public double? SolidusTemperature { get; init; }
        public double? LiquidusTemperature { get; init; }
        public HardnessModel? HardnessModel { get; private set; }

        /// <summary>
        /// Вычисляет плотность материала по объёмным долям его фаз.
        /// </summary>
        public override double GetDensity(in PhaseMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var result = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not SolidMaterialPhase phase)
                    throw new InvalidOperationException("A solid material must contain solid phases.");

                var density = phase.Density.Evaluate(state);
                if (!double.IsFinite(density) || density <= 0.0)
                    throw new InvalidOperationException("Phase density must be finite and positive.");

                result += fraction * density;
            }

            if (!double.IsFinite(result) || result <= 0.0)
                throw new InvalidOperationException("The effective density must be finite and positive.");

            return result;
        }

        /// <summary>
        /// Вычисляет удельную массовую теплоёмкость из объёмных долей и плотностей фаз.
        /// </summary>
        public override double GetSpecificHeat(in PhaseMaterialState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var weightedHeat = 0.0;
            var totalMass = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                if (Phases[i] is not SolidMaterialPhase phase)
                    throw new InvalidOperationException("A solid material must contain solid phases.");

                var heat = phase.SpecificHeat.Evaluate(state);
                var density = phase.Density.Evaluate(state);
                if (!double.IsFinite(heat) || heat < 0.0)
                    throw new InvalidOperationException("Phase specific heat must be finite and nonnegative.");
                if (!double.IsFinite(density) || density <= 0.0)
                    throw new InvalidOperationException("Phase density must be finite and positive.");

                var mass = fraction * density;
                weightedHeat += mass * heat;
                totalMass += mass;
            }

            var result = weightedHeat / totalMass;
            if (!double.IsFinite(totalMass) || totalMass <= 0.0 || !double.IsFinite(result))
                throw new InvalidOperationException("The effective specific heat must be finite and the mass weight must be finite and positive.");

            return result;
        }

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
        /// Задаёт структурные фазы, реакции и химический состав твёрдого материала.
        /// </summary>
        public SolidMaterial(string name, IEnumerable<SolidMaterialPhase> phases, IEnumerable<MetallurgyReaction>? reactions = null, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, bool useHardnessModel = false)
            : base(name, phases, chemicalComposition, FractionBasis.Volume)
        {
            var reactionArray = reactions?.ToArray() ?? Array.Empty<MetallurgyReaction>();
            if (Array.IndexOf(reactionArray, null) >= 0)
                throw new ArgumentException("The reaction collection must not contain null entries.", nameof(reactions));

            Reactions = Array.AsReadOnly(reactionArray);
            MetallurgicalProcessNames = Array.AsReadOnly(reactionArray.Select(reaction => reaction.Name).ToArray());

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
