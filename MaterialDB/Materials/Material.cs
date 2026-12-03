using System.Collections.ObjectModel;
using MaterialDB.MaterialData;
using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    public abstract class Material<TState> where TState : IMaterialState
    {
        private volatile IReadOnlyDictionary<ChemElement, float> _chemicalComposition;

        public string Name { get; }
        public IMaterialProperty<TState> Density { get; }
        public IMaterialProperty<TState> SpecificHeat { get; }
        public IReadOnlyDictionary<ChemElement, float> ChemicalComposition => _chemicalComposition;

        /// <summary>
        /// Создаёт материал с нулевым содержанием каждого элемента по умолчанию.
        /// </summary>
        protected Material(string name, IMaterialProperty<TState> density, IMaterialProperty<TState> specificHeat)
            : this(name, density, specificHeat, null)
        {
        }

        /// <summary>
        /// Создаёт материал и сохраняет копию его химического состава.
        /// </summary>
        protected Material(string name, IMaterialProperty<TState> density, IMaterialProperty<TState> specificHeat, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition)
        {
            Name = name;
            Density = density;
            SpecificHeat = specificHeat;

            var materialComposition = chemicalComposition is null
                ? Enum.GetValues<ChemElement>().Where(element => element != ChemElement.None).ToDictionary(element => element, _ => 0.0f)
                : new Dictionary<ChemElement, float>(chemicalComposition);
            _chemicalComposition = new ReadOnlyDictionary<ChemElement, float>(materialComposition);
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
}
