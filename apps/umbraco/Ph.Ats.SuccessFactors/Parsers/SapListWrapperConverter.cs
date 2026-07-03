using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Parsers
{
    /// <summary>
    /// Reads either:
    ///  - { "results": [ ... ] }  (SAP shape)
    ///  - [ ... ]                (simplified FE shape)
    /// Writes always:
    ///  - { "results": [ ... ] }
    /// </summary>
    public sealed class SapListWrapperConverter<T> : JsonConverter<SapListWrapper<T>>
    {
        public override SapListWrapper<T>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            // FE shape: [ ... ]
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                var list = JsonSerializer.Deserialize<List<T>>(ref reader, options);
                return new SapListWrapper<T> { Results = list };
            }

            // SAP shape: { "results": [ ... ] }
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                using var doc = JsonDocument.ParseValue(ref reader);
                if (doc.RootElement.TryGetProperty("results", out var resultsEl) && resultsEl.ValueKind == JsonValueKind.Array)
                {
                    var list = resultsEl.Deserialize<List<T>>(options);
                    return new SapListWrapper<T> { Results = list };
                }

                // Allow empty object => empty wrapper
                return new SapListWrapper<T> { Results = [] };
            }

            if (reader.TokenType == JsonTokenType.Null)
                return null;

            throw new JsonException($"Invalid SapListWrapper<{typeof(T).Name}> value.");
        }

        public override void Write(Utf8JsonWriter writer, SapListWrapper<T> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("results");
            JsonSerializer.Serialize(writer, value.Results ?? [], options);
            writer.WriteEndObject();
        }
    }
}
