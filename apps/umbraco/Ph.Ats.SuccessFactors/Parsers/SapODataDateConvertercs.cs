using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ph.Ats.SuccessFactors.Services;

namespace Ph.Ats.SuccessFactors.Parsers
{
    /// <summary>
    /// JSON converter for SAP OData v2 date strings.
    /// Reads either SAP OData v2 date strings ("/Date(ms)/") OR ISO date strings ("yyyy-MM-dd" / ISO 8601),
    /// but always writes SAP OData v2 format ("/Date(ms)/").
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/working-with-edm-datetime-data-type?locale=en-US
    /// </remarks>
    public sealed class SapODataDateConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException($"Expected a string for date, got {reader.TokenType}.");

            var s = reader.GetString();
            if (string.IsNullOrWhiteSpace(s))
            {
                throw new JsonException("Date string was null/empty.");
            }

            // 1) Try SAP OData format: "/Date(1492098664000)/"
            if (ODataDateParser.TryParseODataDate(s, out var odataDate))
            {
                return odataDate.Kind == DateTimeKind.Utc
                    ? odataDate
                    : DateTime.SpecifyKind(odataDate, DateTimeKind.Utc);
            }

            // 2) Try ISO "yyyy-MM-dd" (date-only)
            if (DateTime.TryParseExact(s,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var isoDateOnly))
            {
                // date-only -> treat as midnight UTC
                return DateTime.SpecifyKind(isoDateOnly.Date, DateTimeKind.Utc);
            }

            // 3) Try general ISO 8601 date-time (e.g. "2020-06-01T00:00:00Z")
            if (DateTimeOffset.TryParse(s,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var dto))
            {
                return dto.UtcDateTime;
            }

            throw new JsonException($"Unable to parse '{s}' as an SAP OData Date or ISO date.");
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var utc = value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc) // treat Unspecified as UTC
            };

            long ms = new DateTimeOffset(utc).ToUnixTimeMilliseconds();

            writer.WriteStringValue($"/Date({ms.ToString(CultureInfo.InvariantCulture)})/");
        }
    }

    /// <summary>
    /// Nullable wrapper for <see cref="SapODataDateConverter"/> that reads either SAP OData v2 date strings ("/Date(ms)/") OR ISO date strings ("yyyy-MM-dd" / ISO 8601),
    /// but always writes SAP OData v2 format ("/Date(ms)/").
    /// </summary>
    public sealed class SapODataNullableDateConverter : JsonConverter<DateTime?>
    {
        private static readonly SapODataDateConverter Inner = new();

        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            // Delegate to the non-nullable converter
            return Inner.Read(ref reader, typeof(DateTime), options);
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            // Delegate to the non-nullable converter
            Inner.Write(writer, value.Value, options);
        }
    }
}