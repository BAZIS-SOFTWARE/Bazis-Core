using MaterialDB.Compatibility;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MaterialDB.MaterialData
{
    /// <summary>
    /// Читает и пишет материал в прежнем формате файла (Name и CategoryData) без «$type».
    /// Категория «Гидродинамические свойства» определяет жидкость. При её отсутствии загружается твёрдое тело.
    /// </summary>
    public sealed class MaterialDBItemConverter : JsonConverter
    {
        private const string GeneralCategory = "Общие сведения";
        private const string LegacyMediumProperty = "Агрегатное состояние";
        private const string LegacyMediumPath = "['" + GeneralCategory + "'].PropertyData['" + LegacyMediumProperty + "']";
        private const int LegacyGasValue = 2;
        private const string GasNotSupported = "The legacy JSF format for gas materials is no longer supported.";

        /// <inheritdoc/>
        public override bool CanConvert(Type objectType)
        {
            return typeof(MaterialDBItem).IsAssignableFrom(objectType);
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            var material = (MaterialDBItem)value!;
            if (material.TryGetGeneralValue(LegacyMediumProperty, out var medium) && medium == LegacyGasValue)
                throw new JsonSerializationException(GasNotSupported);

            writer.WriteStartObject();
            writer.WritePropertyName(nameof(MaterialDBItem.Name));
            writer.WriteValue(material.Name);
            writer.WritePropertyName(nameof(MaterialDBItem.CategoryData));
            if (material.CategoryData.ContainsKey(GeneralCategory) && material[GeneralCategory].PropertyData.ContainsKey(LegacyMediumProperty))
            {
                var categories = JObject.FromObject(material.CategoryData, serializer);
                var legacyProperty = categories.SelectToken(LegacyMediumPath)?.Parent as JProperty;
                legacyProperty?.Remove();
                categories.WriteTo(writer);
            }
            else
                serializer.Serialize(writer, material.CategoryData);
            writer.WriteEndObject();
        }

        /// <inheritdoc/>
        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            var json = JObject.Load(reader);
            var categories = json[nameof(MaterialDBItem.CategoryData)];
            var material = CreateMaterial(categories);

            material.Name = (string?)json[nameof(MaterialDBItem.Name)] ?? "";
            material.CategoryData = categories?.ToObject<CategoryData>(serializer) ?? new CategoryData();

            new ArgumentKindResolver().Resolve(material);
            return material;
        }

        /// <summary>
        /// Удаляет устаревшую метку из загружаемых данных и выбирает класс материала по категории.
        /// </summary>
        private MaterialDBItem CreateMaterial(JToken? categories)
        {
            var legacyProperty = categories?.SelectToken(LegacyMediumPath)?.Parent as JProperty;
            var row = legacyProperty?.Value.SelectToken("DataTable[0]") as JObject;
            var cell = row?.Properties().FirstOrDefault()?.Value;
            if (cell != null && cell.Type != JTokenType.Null)
            {
                var value = cell.Value<int>();
                if (value == LegacyGasValue)
                    throw new JsonSerializationException(GasNotSupported);
                if (value is not (0 or 1))
                    throw new JsonSerializationException($"Unknown legacy material state value: {value}.");
            }
            legacyProperty?.Remove();

            if (categories is JObject categoryData && categoryData.ContainsKey("Гидродинамические свойства"))
                return new LiquidMaterialItem();

            return new SolidMaterialItem();
        }
    }
}
