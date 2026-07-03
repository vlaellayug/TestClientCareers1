using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// <see cref="DateTimeOffset"/> converter for the non-ISO timestamp format used by iCIMS
    /// (e.g. <c>"2025-04-30 08:05 AM"</c> — date + 12-hour clock + AM/PM marker, no offset).
    /// </summary>
    /// <remarks>
    /// Read behaviour:
    /// <list type="bullet">
    ///   <item>Empty / whitespace / null / non-string token → <c>null</c>.</item>
    ///   <item>Matches the iCIMS exact format <c>"yyyy-MM-dd hh:mm tt"</c> → parses, assumed UTC, normalised to UTC.</item>
    ///   <item>Otherwise tries a permissive <see cref="DateTimeOffset.TryParse(string, IFormatProvider, DateTimeStyles, out DateTimeOffset)"/> with <see cref="CultureInfo.InvariantCulture"/> as a fallback for any tenant that returns ISO-8601 instead.</item>
    ///   <item>Anything else → <c>null</c> (we deliberately swallow parse failures so one bad timestamp doesn't fail an entire <c>IcimsJob</c> deserialise).</item>
    /// </list>
    /// Write behaviour: emits the iCIMS exact format so round-trips through this DTO stay shape-stable.
    /// </remarks>
    public sealed class IcimsDateTimeOffsetConverter : JsonConverter<DateTimeOffset?>
    {
        private const string IcimsFormat = "yyyy-MM-dd hh:mm tt";

        public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                return null;
            }

            var value = reader.GetString();
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (DateTimeOffset.TryParseExact(value, IcimsFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var exact))
            {
                return exact;
            }

            if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var fallback))
            {
                return fallback;
            }

            return null;
        }

        public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStringValue(value.Value.ToString(IcimsFormat, CultureInfo.InvariantCulture));
            }
        }
    }
}
