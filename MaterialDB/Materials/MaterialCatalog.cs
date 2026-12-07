using System.Collections.ObjectModel;

namespace MaterialDB.Materials
{
    /// <summary>
    /// Хранит материалы проекта по ключам, используемым при сохранении назначений.
    /// </summary>
    public sealed class MaterialCatalog : ReadOnlyDictionary<string, Material>
    {
        public string Name { get; }

        public MaterialCatalog(string name, IEnumerable<KeyValuePair<string, Material>> materials)
            : base(new Dictionary<string, Material>(materials, StringComparer.Ordinal))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            var registered = new HashSet<Material>(ReferenceEqualityComparer.Instance);
            foreach (var entry in this)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(entry.Key);
                ArgumentNullException.ThrowIfNull(entry.Value);
                if (!registered.Add(entry.Value))
                    throw new ArgumentException("Each material instance must have exactly one catalog key.", nameof(materials));
            }

            Name = name;
        }

        /// <summary>
        /// Возвращает ключ объекта материала, назначенного в проекте.
        /// </summary>
        public string GetKey(Material material)
        {
            ArgumentNullException.ThrowIfNull(material);
            foreach (var entry in this)
            {
                if (ReferenceEquals(entry.Value, material))
                    return entry.Key;
            }

            throw new InvalidOperationException($"Material '{material.Name}' is not registered in catalog '{Name}'.");
        }
    }
}
