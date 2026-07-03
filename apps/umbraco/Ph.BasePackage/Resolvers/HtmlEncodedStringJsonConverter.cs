using System.Text.Json;
using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Resolvers
{
    /// <summary>
    /// Serialises <see cref="IHtmlEncodedString"/> by writing its string representation directly.
    /// </summary>
    public sealed class HtmlEncodedStringJsonConverter : JsonConverter<IHtmlEncodedString?>
    {
        public override IHtmlEncodedString? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => throw new NotSupportedException("Deserializing IHtmlEncodedString is not supported.");

        public override void Write(Utf8JsonWriter writer, IHtmlEncodedString? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            // This is already HTML-encoded according to Umbraco’s contract.
            writer.WriteStringValue(value.ToString());
        }
    }
}
