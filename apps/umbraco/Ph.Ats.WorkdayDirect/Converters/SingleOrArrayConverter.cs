using System.Text.Json;
using System.Text.Json.Serialization;
using System.Buffers;
using System.Text;

namespace Ph.Ats.WorkdayDirect.Converters
{
    /// <summary>
    /// Our JSON can contain either a single value or an array of values.
    /// We also want to coerce primitive types into strings.
    /// </summary>
    public sealed class SingleOrArrayConverter<T> : JsonConverter<List<T>>
    {
        public override List<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var list = new List<T>();

            if (reader.TokenType == JsonTokenType.StartArray)
            {
                reader.Read(); // consume '['
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    list.Add(SingleOrArrayConverter<T>.ReadSingleValue(ref reader, options));
                    reader.Read();
                }
            }
            else
            {
                list.Add(SingleOrArrayConverter<T>.ReadSingleValue(ref reader, options));
            }

            return list;
        }

        private static T ReadSingleValue(ref Utf8JsonReader reader, JsonSerializerOptions options)
        {
            // if they asked for strings, coerce any primitive into string
            if (typeof(T) == typeof(string))
            {
                string? s = reader.TokenType switch
                {
                    JsonTokenType.String => reader.GetString(),
                    // number: grab the text out of ValueSpan/ValueSequence
                    JsonTokenType.Number => ExtractRawJson(ref reader),
                    JsonTokenType.True => "true",
                    JsonTokenType.False => "false",
                    JsonTokenType.Null => null,

                    _ => throw new JsonException($"Unexpected token {reader.TokenType}")
                };
                return (T)(object)(s!);
            }

            // fallback for other T
            return JsonSerializer.Deserialize<T>(ref reader, options)!;
        }

        private static string ExtractRawJson(ref Utf8JsonReader reader)
        {
            // if the reader buffer is in one span:
            if (!reader.HasValueSequence)
            {
                // this gives you the exact characters (e.g. "12" or "12.34")
                return Encoding.UTF8.GetString(reader.ValueSpan);
            }

            // otherwise it's split over multiple segments:
            var bytes = reader.ValueSequence.ToArray();
            return Encoding.UTF8.GetString(bytes);
        }

        public override void Write(Utf8JsonWriter writer, List<T> value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (var item in value)
                JsonSerializer.Serialize(writer, item, options);
            writer.WriteEndArray();
        }
    }



}
