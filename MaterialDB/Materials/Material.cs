using System.Collections.ObjectModel;
using MaterialDB.MaterialData;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public abstract class Material
    {
        private volatile IReadOnlyDictionary<ChemElement, float> _chemicalComposition;

        public string Name { get; }
        public IReadOnlyList<MaterialPhase> Phases { get; }
        public FractionBasis FractionBasis { get; }
        public FractionBasis InitialFractionBasis { get; internal init; }
        public IReadOnlyDictionary<ChemElement, float> ChemicalComposition => _chemicalComposition;

        /// <summary>
        /// Создаёт материал, копирует упорядоченный список фаз и химический состав.
        /// </summary>
        protected Material(string name, IEnumerable<MaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, FractionBasis fractionBasis = FractionBasis.Volume)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(phases);
            if (!Enum.IsDefined(fractionBasis))
                throw new ArgumentOutOfRangeException(nameof(fractionBasis), "The phase fraction basis must be Volume or Mass.");

            var materialPhases = phases.ToArray();
            if (materialPhases.Length == 0)
                throw new ArgumentException("The material must contain at least one phase.", nameof(phases));

            var phaseNames = new HashSet<string>(StringComparer.Ordinal);
            var totalFraction = 0.0;
            foreach (var phase in materialPhases)
            {
                if (phase is null || !phaseNames.Add(phase.Name))
                    throw new ArgumentException("Material phases must be nonnull and have unique names.", nameof(phases));

                totalFraction += phase.InitialFraction;
            }

            if (Math.Abs(totalFraction - 1.0) > MaterialPhase.FractionSumTolerance)
                throw new ArgumentException("Initial fractions must sum to one within 1e-6.", nameof(phases));

            Name = name;
            Phases = Array.AsReadOnly(materialPhases);
            FractionBasis = fractionBasis;
            InitialFractionBasis = fractionBasis;

            var materialComposition = chemicalComposition is null
                ? Enum.GetValues<ChemElement>().Where(element => element != ChemElement.None).ToDictionary(element => element, _ => 0.0f)
                : new Dictionary<ChemElement, float>(chemicalComposition);
            _chemicalComposition = new ReadOnlyDictionary<ChemElement, float>(materialComposition);
        }

        /// <summary>
        /// Проверяет число, диапазон и сумму текущих долей фаз точки.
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
        /// Проверяет и заменяет химический состав материала, пересчитывая зависимые модели.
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

            var updatedComposition = new ReadOnlyDictionary<ChemElement, float>(values);
            RebuildChemicalModels(updatedComposition);
            _chemicalComposition = updatedComposition;
        }

        /// <summary>
        /// Пересчитывает зависимые модели перед сохранением нового состава.
        /// </summary>
        private protected virtual void RebuildChemicalModels(IReadOnlyDictionary<ChemElement, float> chemicalComposition)
        {
        }
    }

    public abstract class Material<TState> : Material where TState : IMaterialState
    {
        /// <summary>
        /// Создаёт материал со свойствами, вычисляемыми по состоянию заданного типа.
        /// </summary>
        protected Material(string name, IEnumerable<MaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition = null, FractionBasis fractionBasis = FractionBasis.Volume)
            : base(name, phases, chemicalComposition, fractionBasis)
        {
        }

        /// <summary>
        /// Вычисляет эффективную плотность по текущим долям фаз с учётом их основания.
        /// </summary>
        public abstract double GetDensity(in TState state);

        /// <summary>
        /// Вычисляет удельную массовую теплоёмкость при фиксированном фазовом составе.
        /// </summary>
        public abstract double GetSpecificHeat(in TState state);
    }
}
