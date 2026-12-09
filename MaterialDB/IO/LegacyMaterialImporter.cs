using System.Data;
using System.Globalization;
using MaterialDB.MaterialData;
using MaterialDB.MaterialProperties;
using MaterialDB.Materials;
using MaterialDB.Models;
using MaterialDB.State;
using MaterialDB.Utilities;

namespace MaterialDB.IO
{
    /// <summary>
    /// Предоставляет имена процессов из старого файла для подготовки тепловой задачи.
    /// </summary>
    public interface ILegacyPhaseReactionNames
    {
        IReadOnlyList<string> LegacyReactionNames { get; }
    }

    /// <summary>
    /// Предоставляет закон упрочнения из общих сведений старого материала.
    /// </summary>
    public interface ILegacyHardeningLaw
    {
        HardeningLawKind? LegacyHardeningLaw { get; }
    }

    /// <summary>
    /// Преобразует записи старой базы в доменные материалы при загрузке проекта.
    /// </summary>
    public sealed class LegacyMaterialImporter
    {
        public MaterialCatalog Import(MaterialDBData database)
        {
            ArgumentNullException.ThrowIfNull(database);
            var materials = database.Select(entry => new KeyValuePair<string, Material>(entry.Key, Import(entry.Value)));
            return new MaterialCatalog(database.Name, materials);
        }

        public Material Import(MaterialDBItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            var composition = ReadChemicalComposition(item);
            var structure = FindTable(item, CategoryEnum.General, "Структура");
            var phases = structure?.Rows.Cast<DataRow>().Select(row => new
            {
                Name = Convert.ToString(row[0], CultureInfo.InvariantCulture)!,
                VolumeFraction = Convert.ToDouble(row[1], CultureInfo.InvariantCulture)
            }).ToArray();

            if (phases is not { Length: > 0 })
                phases = [new { Name = "phase", VolumeFraction = 1.0 }];

            if (item is LiquidMaterialItem)
            {
                var fluidPhases = phases.Select(phase => new FluidMaterialPhase(
                    phase.Name,
                    ReadFluidProperty(item, CategoryEnum.Thermal, "Плотность", phase.Name),
                    ReadFluidProperty(item, CategoryEnum.Thermal, "Теплоемкость", phase.Name),
                    ReadFluidProperty(item, CategoryEnum.Thermal, "Теплопроводность", phase.Name),
                    ReadFluidProperty(item, CategoryEnum.Fluid, "Динамическая вязкость", phase.Name),
                    phase.VolumeFraction));
                var pressure = item.TryGetGeneralValue("Опорное давление", out var referencePressure) ? referencePressure : 1.0;
                return new FluidMaterial(item.Name, fluidPhases, composition)
                {
                    ReferencePressure = pressure
                };
            }

            HardeningLawKind? hardeningLaw = null;
            if (FindTable(item, CategoryEnum.Mechanical, "Предел текучести") is { Rows.Count: > 0 })
            {
                var mode = item.TryGetGeneralValue("Модель упрочнения", out var storedMode) ? storedMode : 2.0;
                hardeningLaw = mode switch
                {
                    1 => HardeningLawKind.Linear,
                    2 => HardeningLawKind.Exponential,
                    _ => null
                };
            }

            var solidPhases = phases.Select(phase => ReadSolidPhase(item, phase.Name, phase.VolumeFraction, hardeningLaw));
            var crystallization = FindTable(item, CategoryEnum.General, "Кристаллизация");
            var temperatures = crystallization?.Rows.Cast<DataRow>().ToDictionary(row => row[0].ToString()!, row => Convert.ToDouble(row[1], CultureInfo.InvariantCulture));
            var processNames = item.CategoryData.ContainsKey("Металлургия")
                ? item["Металлургия"].PropertyData.Values.Select(property => property.Name).ToArray()
                : Array.Empty<string>();
            double? solidusTemperature = temperatures != null && temperatures.TryGetValue("TS", out var solidus) ? solidus : null;
            double? liquidusTemperature = temperatures != null && temperatures.TryGetValue("TL", out var liquidus) ? liquidus : null;
            if (solidusTemperature is null && liquidusTemperature is null && processNames.Length == 0)
            {
                if (hardeningLaw is { } law)
                    return new ImportedSolidMaterial(item.Name, solidPhases, composition, law);

                return new SolidMaterial(item.Name, solidPhases, chemicalComposition: composition);
            }

            return new ImportedMetalicMaterial(item.Name, solidPhases, composition, processNames, hardeningLaw)
            {
                SolidusTemperature = solidusTemperature,
                LiquidusTemperature = liquidusTemperature
            };
        }

        private SolidMaterialPhase ReadSolidPhase(MaterialDBItem item, string phase, double fraction, HardeningLawKind? hardeningLaw)
        {
            var mechanicalCategory = CategoryEnum.Mechanical;
            var thermalCategory = CategoryEnum.Thermal;
            var orthotropic = item.TryGetGeneralValue("Модель материала", out var model) && model == (int)MaterialModel.Orthotropic;
            var young = ReadDirectionalProperty(item, mechanicalCategory, "Модуль Юнга", phase, orthotropic);
            var expansion = ReadDirectionalProperty(item, mechanicalCategory, "ТКЛР", phase, orthotropic);
            var poisson = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Коэффициент Пуассона", phase);
            var mechanics = new SolidMechanicalProperties(young, poisson, expansion);
            var yieldStrength = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Предел текучести", phase);
            if (yieldStrength is not UnspecifiedProperty<PhaseMaterialState>)
            {
                if (hardeningLaw.HasValue)
                {
                    var tensileStrength = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Предел прочности", phase);
                    var coefficient = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Коэффициент упрочнения", phase);
                    mechanics.SetPlasticity(yieldStrength, tensileStrength, coefficient);
                }
                else
                {
                    mechanics.SetPlasticity(yieldStrength);
                }
            }

            var conductivity = ReadDirectionalProperty(item, thermalCategory, "Теплопроводность", phase, orthotropic);
            var density = ReadTemperatureProperty<PhaseMaterialState>(item, thermalCategory, "Плотность", phase);
            var specificHeat = ReadTemperatureProperty<PhaseMaterialState>(item, thermalCategory, "Теплоемкость", phase);
            return new SolidMaterialPhase(phase, density, specificHeat, conductivity, mechanics, fraction);
        }

        private OrthotropicProperty<PhaseMaterialState> ReadDirectionalProperty(MaterialDBItem item, CategoryEnum category, string name, string phase, bool orthotropic)
        {
            if (!orthotropic)
            {
                var property = ReadTemperatureProperty<PhaseMaterialState>(item, category, name, phase);
                return new OrthotropicProperty<PhaseMaterialState>(property, property, property);
            }

            var x = ReadTemperatureProperty<PhaseMaterialState>(item, category, name + " X", phase);
            var y = ReadTemperatureProperty<PhaseMaterialState>(item, category, name + " Y", phase);
            var z = ReadTemperatureProperty<PhaseMaterialState>(item, category, name + " Z", phase);
            return new OrthotropicProperty<PhaseMaterialState>(x, y, z);
        }

        private IMaterialProperty<FluidMaterialState> ReadFluidProperty(MaterialDBItem item, CategoryEnum category, string name, string phase)
        {
            var table = FindTable(item, category, name);
            if (table is not { Rows.Count: > 1, Columns.Count: > 2 }
                || item[category][name].ArgumentKind != ArgumentKind.TemperaturePressure)
                return ReadTemperatureProperty<FluidMaterialState>(item, category, name, phase);

            var rows = table.Rows.Cast<DataRow>().ToArray();
            var temperatures = rows.Select(row => Convert.ToDouble(row[0], CultureInfo.InvariantCulture)).ToArray();
            var columns = table.Columns.Cast<DataColumn>().Skip(1).ToArray();
            var pressures = columns.Select(column => double.Parse(column.ColumnName.AsSpan(2), CultureInfo.InvariantCulture)).ToArray();
            var values = new double[rows.Length, columns.Length];
            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < columns.Length; column++)
                    values[row, column] = Convert.ToDouble(rows[row][columns[column]], CultureInfo.InvariantCulture);
            }

            if (name == "Плотность")
                return new TemperaturePressureDensity(temperatures, pressures, values);

            return new Tabled2DProperty<FluidMaterialState>(temperatures, pressures, values, "pressure", state => state.Pressure, 0.0);
        }

        private IMaterialProperty<TState> ReadTemperatureProperty<TState>(MaterialDBItem item, CategoryEnum category, string name, string phase) where TState : IMaterialState
        {
            var table = FindTable(item, category, name);
            if (table is not { Rows.Count: > 0, Columns.Count: > 0 })
                return new UnspecifiedProperty<TState>(item.Name, name, phase);

            var valueColumn = table.Columns.IndexOf(phase);
            if (valueColumn <= 0)
            {
                if (table.Columns.Count == 2 && item[category][name].ArgumentKind != ArgumentKind.TemperaturePressure)
                    valueColumn = 1;
                else if (table.Columns.Count == 1 && table.Rows.Count == 1)
                    valueColumn = 0;
                else
                    return new UnspecifiedProperty<TState>(item.Name, name, phase);
            }

            var rows = table.Rows.Cast<DataRow>().ToArray();
            if (rows.Any(row => row.IsNull(valueColumn)))
                return new UnspecifiedProperty<TState>(item.Name, name, phase);

            var values = rows.Select(row => Convert.ToSingle(row[valueColumn], CultureInfo.InvariantCulture)).ToArray();
            if (values.Length == 1)
                return new ConstantProperty<TState>(values[0]);

            var temperatures = rows.Select(row => Convert.ToSingle(row[0], CultureInfo.InvariantCulture)).ToArray();
            return new LegacyTemperatureProperty<TState>(temperatures, values);
        }

        private DataTable? FindTable(MaterialDBItem item, CategoryEnum category, string name)
        {
            var categoryName = item.CategoryDic[category];
            if (!item.CategoryData.ContainsKey(categoryName))
                return null;

            var properties = item[category].PropertyData;
            return properties.ContainsKey(name) ? properties[name].DataTable : null;
        }

        private Dictionary<ChemElement, float>? ReadChemicalComposition(MaterialDBItem item)
        {
            var table = FindTable(item, CategoryEnum.General, "Химический состав");
            if (table == null)
                return null;

            var composition = new Dictionary<ChemElement, float>();
            foreach (DataRow row in table.Rows)
            {
                if (Enum.TryParse<ChemElement>(row[0].ToString(), out var element)
                    && Enum.IsDefined(element) && element != ChemElement.None && !row.IsNull(1))
                    composition[element] = Convert.ToSingle(row[1], CultureInfo.InvariantCulture);
            }

            return composition;
        }

        private sealed class ImportedSolidMaterial : SolidMaterial, ILegacyHardeningLaw
        {
            public HardeningLawKind? LegacyHardeningLaw { get; }

            public ImportedSolidMaterial(string name, IEnumerable<SolidMaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition, HardeningLawKind hardeningLaw)
                : base(name, phases, chemicalComposition: chemicalComposition)
            {
                LegacyHardeningLaw = hardeningLaw;
            }
        }

        /// <summary>
        /// Хранит данные совместимости, прочитанные вместе с металлическим материалом.
        /// </summary>
        private sealed class ImportedMetalicMaterial : MetalicMaterial, ILegacyPhaseReactionNames, ILegacyHardeningLaw
        {
            public IReadOnlyList<string> LegacyReactionNames { get; }
            public HardeningLawKind? LegacyHardeningLaw { get; }

            public ImportedMetalicMaterial(string name, IEnumerable<SolidMaterialPhase> phases, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition, string[] processNames, HardeningLawKind? hardeningLaw)
                : base(name, phases, chemicalComposition: chemicalComposition)
            {
                LegacyReactionNames = Array.AsReadOnly(processNames);
                LegacyHardeningLaw = hardeningLaw;
            }
        }

        /// <summary>
        /// Сохраняет порядок строк и поведение интерполяции старой базы.
        /// </summary>
        private sealed class LegacyTemperatureProperty<TState>(float[] temperatures, float[] values) : IMaterialProperty<TState> where TState : IMaterialState
        {
            public double Evaluate(in TState state) => InterpolationSearch.InterpolatedValue(temperatures, values, (float)state.Temperature);
        }

        /// <summary>
        /// Сохраняет возможность открыть базу с незаполненными свойствами.
        /// </summary>
        private sealed class UnspecifiedProperty<TState>(string material, string property, string phase) : IMaterialProperty<TState> where TState : IMaterialState
        {
            public double Evaluate(in TState state) => throw new InvalidOperationException($"Material '{material}' has no values for '{property}' in phase '{phase}'.");
        }
    }
}
