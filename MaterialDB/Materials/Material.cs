using System.Collections.ObjectModel;
using MaterialDB.MaterialData;
using MaterialDB.Models;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public abstract class Material
    {
        private volatile IReadOnlyDictionary<ChemElement, float> _chemicalComposition;

        public string Name { get; }
        public abstract IReadOnlyList<MaterialPhase> Phases { get; }
        public IReadOnlyList<PhaseReaction> PhaseTransitions { get; }
        public IReadOnlyDictionary<ChemElement, float> ChemicalComposition => _chemicalComposition;

        /// <summary>
        /// Проверяет фазы и копирует переходы и химический состав материала.
        /// </summary>
        protected Material(string name, IReadOnlyList<MaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, IEnumerable<PhaseReaction>? phaseTransitions = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(phases);

            if (phases.Count == 0)
                throw new ArgumentException("The material must contain at least one phase.", nameof(phases));

            var phaseNames = new HashSet<string>(StringComparer.Ordinal);
            var totalFraction = 0.0;
            foreach (var phase in phases)
            {
                if (phase is null || !phaseNames.Add(phase.Name))
                    throw new ArgumentException("Material phases must be nonnull and have unique names.", nameof(phases));

                totalFraction += phase.InitialFraction;
            }

            if (Math.Abs(totalFraction - 1.0) > MaterialPhase.FractionSumTolerance)
                throw new ArgumentException("Initial fractions must sum to one within 1e-6.", nameof(phases));

            var materialTransitions = phaseTransitions?.ToArray() ?? Array.Empty<PhaseReaction>();
            foreach (var transition in materialTransitions)
            {
                if (transition is null)
                    throw new ArgumentException("The phase transition collection must not contain null entries.", nameof(phaseTransitions));

                if (transition.SourcePhaseIndex >= phases.Count || transition.ProductPhaseIndex >= phases.Count)
                    throw new ArgumentException("Both phases of each transition must belong to the material.", nameof(phaseTransitions));
            }

            Name = name;
            PhaseTransitions = Array.AsReadOnly(materialTransitions);

            var materialComposition = chemicalComposition is null
                ? Enum.GetValues<ChemElement>().Where(element => element != ChemElement.None).ToDictionary(element => element, _ => 0.0f)
                : new Dictionary<ChemElement, float>(chemicalComposition);
            _chemicalComposition = new ReadOnlyDictionary<ChemElement, float>(materialComposition);
        }

        /// <summary>
        /// Проверяет число, диапазон и сумму текущих объёмных долей фаз точки.
        /// </summary>
        protected ReadOnlySpan<double> GetValidatedPhaseFractions(PhaseMaterialState state)
        {
            ArgumentNullException.ThrowIfNull(state);
            var fractions = state.PhaseFractions.Span;
            if (fractions.Length != Phases.Count)
                throw new ArgumentException("The number of phase fractions must match the number of material phases.", nameof(state));

            var totalFraction = 0.0;
            foreach (var fraction in fractions)
            {
                if (!double.IsFinite(fraction) || fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Phase fractions must be finite and between zero and one.", nameof(state));

                totalFraction += fraction;
            }

            if (Math.Abs(totalFraction - 1.0) > MaterialPhase.FractionSumTolerance)
                throw new ArgumentException("Phase fractions must sum to one within 1e-6.", nameof(state));

            return fractions;
        }

        /// <summary>
        /// Проверяет и заменяет химический состав материала.
        /// </summary>
        public void UpdateChemicalComposition(IEnumerable<KeyValuePair<ChemElement, float>> chemicalComposition)
        {
            ArgumentNullException.ThrowIfNull(chemicalComposition);

            var values = new Dictionary<ChemElement, float>(chemicalComposition);
            foreach (var element in values)
            {
                if (!float.IsFinite(element.Value) || element.Value < 0.0f)
                    throw new ArgumentException($"The content of element {element.Key} must be finite and nonnegative.", nameof(chemicalComposition));
            }

            _chemicalComposition = new ReadOnlyDictionary<ChemElement, float>(values);
        }
    }

    public abstract class Material<TState> : Material where TState : PhaseMaterialState
    {
        public sealed override IReadOnlyList<MaterialPhase<TState>> Phases { get; }

        /// <summary>
        /// Копирует типизированные фазы и создаёт материал со свойствами для заданного состояния.
        /// </summary>
        protected Material(string name, IEnumerable<MaterialPhase<TState>> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, IEnumerable<PhaseReaction>? phaseTransitions = null)
            : this(name, phases is null ? throw new ArgumentNullException(nameof(phases)) : Array.AsReadOnly<MaterialPhase<TState>>([.. phases]), chemicalComposition, phaseTransitions)
        {
        }

        /// <summary>
        /// Сохраняет единственную копию списка фаз после проверки в базовом классе.
        /// </summary>
        private Material(string name, ReadOnlyCollection<MaterialPhase<TState>> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition, IEnumerable<PhaseReaction>? phaseTransitions)
            : base(name, phases, chemicalComposition, phaseTransitions)
        {
            Phases = phases;
        }

        /// <summary>
        /// Вычисляет эффективную плотность по текущим объёмным долям фаз.
        /// </summary>
        public virtual double GetDensity(in TState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var effectiveDensity = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                var phase = Phases[i];
                var density = phase.Density.Evaluate(in state);
                if (!double.IsFinite(density) || density <= 0.0)
                    throw new InvalidOperationException("Phase density must be finite and positive.");

                effectiveDensity += fraction * density;
            }

            if (!double.IsFinite(effectiveDensity) || effectiveDensity <= 0.0)
                throw new InvalidOperationException("The effective density must be finite and positive.");
            return effectiveDensity;
        }

        /// <summary>
        /// Вычисляет удельную теплоёмкость в Дж/(кг·К), используя объёмные доли и плотности фаз.
        /// </summary>
        public virtual double GetSpecificHeat(in TState state)
        {
            var fractions = GetValidatedPhaseFractions(state);
            var volumetricHeatCapacity = 0.0;
            var effectiveDensity = 0.0;
            for (var i = 0; i < fractions.Length; i++)
            {
                var fraction = fractions[i];
                if (fraction == 0.0)
                    continue;

                var phase = Phases[i];
                var heat = phase.SpecificHeat.Evaluate(in state);
                var density = phase.Density.Evaluate(in state);
                if (!double.IsFinite(heat) || heat < 0.0)
                    throw new InvalidOperationException("Phase specific heat must be finite and nonnegative.");
                if (!double.IsFinite(density) || density <= 0.0)
                    throw new InvalidOperationException("Phase density must be finite and positive.");

                var massWeight = fraction * density;
                volumetricHeatCapacity += massWeight * heat;
                effectiveDensity += massWeight;
            }

            var specificHeat = volumetricHeatCapacity / effectiveDensity;
            if (!double.IsFinite(effectiveDensity) || effectiveDensity <= 0.0 || !double.IsFinite(specificHeat))
                throw new InvalidOperationException("The effective specific heat must be finite and the effective density must be finite and positive.");
            return specificHeat;
        }
    }
}
