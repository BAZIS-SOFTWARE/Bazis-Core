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
                Fraction = Convert.ToDouble(row[1], CultureInfo.InvariantCulture)
            }).ToArray();

            if (phases is not { Length: > 0 })
                phases = [new { Name = "phase", Fraction = 1.0 }];

            if (item is LiquidMaterialItem)
            {
                var fluidPhases = phases.Select(phase => new FluidMaterialPhase(
                    phase.Name,
                    ReadFluidProperty(item, CategoryEnum.Thermal, "Плотность", phase.Name),
                    ReadFluidProperty(item, CategoryEnum.Thermal, "Теплоемкость", phase.Name),
                    ReadFluidProperty(item, CategoryEnum.Thermal, "Теплопроводность", phase.Name),
                    ReadFluidProperty(item, CategoryEnum.Fluid, "Динамическая вязкость", phase.Name),
                    phase.Fraction));
                var pressure = item.TryGetGeneralValue("Опорное давление", out var referencePressure) ? referencePressure : 1.0;
                return new FluidMaterial(item.Name, fluidPhases, composition, structure == null ? FractionBasis.Volume : FractionBasis.Mass)
                {
                    ReferencePressure = pressure
                };
            }

            var solidPhases = phases.Select(phase => ReadSolidPhase(item, phase.Name, phase.Fraction));
            var crystallization = FindTable(item, CategoryEnum.General, "Кристаллизация");
            var temperatures = crystallization?.Rows.Cast<DataRow>().ToDictionary(row => row[0].ToString()!, row => Convert.ToDouble(row[1], CultureInfo.InvariantCulture));
            var processNames = item.CategoryData.ContainsKey("Металлургия")
                ? item["Металлургия"].PropertyData.Values.Select(property => property.Name).ToArray()
                : Array.Empty<string>();
            var result = new SolidMaterial(item.Name, solidPhases, chemicalComposition: composition)
            {
                InitialFractionBasis = structure == null ? FractionBasis.Volume : FractionBasis.Mass,
                SolidusTemperature = temperatures != null && temperatures.TryGetValue("TS", out var solidus) ? solidus : null,
                LiquidusTemperature = temperatures != null && temperatures.TryGetValue("TL", out var liquidus) ? liquidus : null,
                MetallurgicalProcessNames = Array.AsReadOnly(processNames)
            };

            var hardnessSettings = FindTable(item, CategoryEnum.General, "Модель твердости");
            if (item.TryGetGeneralValue("Модель твердости", out var hardnessMode) && hardnessMode == 1
                && hardnessSettings is { Columns.Count: 6 } && result.Phases.Count >= 5)
            {
                var indices = hardnessSettings.Rows[0].ItemArray.Skip(1).Select(index => Convert.ToInt32(index, CultureInfo.InvariantCulture)).ToArray();
                result.UseHardnessModel = true;
                result.HardnessModel!.Configure(indices);
            }

            return result;
        }

        private SolidMaterialPhase ReadSolidPhase(MaterialDBItem item, string phase, double fraction)
        {
            var mechanicalCategory = CategoryEnum.Mechanical;
            var thermalCategory = CategoryEnum.Thermal;
            var orthotropic = item.TryGetGeneralValue("Модель материала", out var model) && model == (int)MaterialModel.Orthotropic;
            var young = ReadDirectionalProperty(item, mechanicalCategory, "Модуль Юнга", phase, orthotropic);
            var expansion = ReadDirectionalProperty(item, mechanicalCategory, "ТКЛР", phase, orthotropic);
            var poisson = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Коэффициент Пуассона", phase);
            PlasticityModel? plasticity = null;
            if (FindTable(item, mechanicalCategory, "Предел текучести") is { Rows.Count: > 0 })
            {
                var yield = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Предел текучести", phase);
                var slope = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Коэффициент упрочнения", phase);
                var tensile = ReadTemperatureProperty<PhaseMaterialState>(item, mechanicalCategory, "Предел прочности", phase);
                var hardening = item.TryGetGeneralValue("Модель упрочнения", out var mode) ? mode : 2.0;
                plasticity = hardening switch
                {
                    1 => new LinearHardeningModel(yield, slope, tensile),
                    2 => new ExponentialHardeningModel(yield, slope, tensile),
                    _ => new IdealPlasticityModel(yield)
                };
            }

            var mechanics = new SolidMechanicalProperties(young, poisson, expansion, plasticity);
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
