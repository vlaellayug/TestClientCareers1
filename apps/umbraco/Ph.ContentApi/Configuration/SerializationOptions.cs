using System.Text.Json;

namespace Ph.ContentApi.Configuration
{
    public static class SerializationOptions
    {
        public static readonly HashSet<string> ExcludedContentProperties =
        [
            "Content", "ContentSet", "Parent", "Children", "Ancestors", "Descendants",
            "PublishedValueFallback", "ContentType", "Properties", "VariationContext",
            "FormPicker", "WriterId", "CreatorId", "ChildrenForAllCultures", "Cultures", "CreateDate",
            "UpdateDate", "ItemType", "HasFormPicker", "DateModified", "DateCreated", "Key", "Id",
            "Name", "Path", "Level", "TemplateId", "SortOrder", "UrlSegment"
        ];

        public static readonly HashSet<string> ExcludedElementProperties =
        [
            "ContentUdi", "SettingsUdi", "Settings", "Content", "Properties", "Key", "FallbackValue", "ContentType"
        ];

        public static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }
}