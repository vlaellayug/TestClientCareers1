using System.Text.Json.Serialization;

namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// The pick list options response
    /// </summary>
    public sealed class PicklistOptionResponse : ISapODataResponse<PicklistOption>
    {
        /// <summary>
        /// The returned data root
        /// </summary>
        [JsonPropertyName("d")]
        public SapWrapper<PicklistOption> Data { get; set; } = new();

        /// <summary>
        /// Gets whether this has data with results
        /// </summary>
        [JsonIgnore]
        public bool HasResults => this.Data.HasResults;
    }

    public sealed class PicklistLabelResponse : ISapODataResponse<PicklistLabel>
    {
        [JsonPropertyName("d")]
        public SapWrapper<PicklistLabel> Data { get; set; } = new();

        [JsonIgnore]
        public bool HasResults => Data.HasResults;
    }

    public sealed class PicklistLabel
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("optionId")]
        public string? OptionId { get; set; }

        [JsonPropertyName("locale")]
        public string? Locale { get; set; }

        [JsonPropertyName("label")]
        public string? Label { get; set; }

        // When you do &$expand=picklistOption
        [JsonPropertyName("picklistOption")]
        public PicklistOption? PicklistOption { get; set; }

        public override string ToString() => $"{Label} ({Locale})";
    }

    /// <summary>
    /// The option that contains multiple localised labels
    /// </summary>
    public sealed class PicklistOption
    {
        /// <summary>
        /// Option ID
        /// </summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>
        /// The string code
        /// </summary>
        [JsonPropertyName("externalCode")]
        public string? ExternalCode { get; set; }

        /// <summary>
        /// Used for sorting
        /// </summary>
        [JsonPropertyName("sortOrder")]
        public int SortOrder { get; set; } = 0;

        // --- Expanded Properties ---

        /// <summary>
        /// The localised labels (values) associated with this option
        /// </summary>
        [JsonPropertyName("picklistLabels")]
        public SapListWrapper<PicklistLabel>? PicklistLabels { get; set; }

        // Handles the self-referencing parent structure (if expanded)

        /// <summary>
        /// Gets the parent pick list option if expanded (but default is null)
        /// </summary>
        [JsonPropertyName("parentPicklistOption")]
        public PicklistOption? ParentPicklistOption { get; set; }

        [JsonIgnore]
        public string? Label => GetLabel();

        public string? GetLabel(string locale = DefaultValues.Locale)
        {
            var effectiveLocale = string.IsNullOrWhiteSpace(locale)
                ? DefaultValues.Locale
                : locale;

            var labels = PicklistLabels?.Results;
            if (labels == null || labels.Count == 0)
                return FirstNonEmpty(ExternalCode, Id);

            var label = labels
                .FirstOrDefault(l =>
                    string.Equals(l.Locale, effectiveLocale, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(l.Label))
                ?.Label
                ?? labels.FirstOrDefault(l =>
                    string.Equals(l.Locale, DefaultValues.Locale, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(l.Label))
                ?.Label
                ?? labels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l.Label))
                ?.Label;

            return FirstNonEmpty(label, ExternalCode, Id);
        }

        public string? GetValue(PicklistValueType type, string locale = DefaultValues.Locale) =>
            type switch
            {
                PicklistValueType.Label => GetLabel(locale),
                PicklistValueType.ExternalCode => FirstNonEmpty(ExternalCode, Id),
                PicklistValueType.Id => Id,
                _ => null
            };

        public override string ToString() => FirstNonEmpty(Label, ExternalCode, Id) ?? string.Empty;

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
    }

    /// <summary>
    /// Represents the item we want to select from a PickList
    /// </summary>
    public enum PicklistValueType
    {
        Label,          // Returns localized text (e.g. "Full Time")
        ExternalCode,   // Returns the code (e.g. "employType_Full_time")
        Id              // Returns the numeric ID (e.g. "3979")
    }

    /// <summary>
    /// Used for ordering pick lists
    /// </summary>
    public enum PickListOrderByType
    {
        Default,
        AlphaLabel
    }

    // The summary object you want to return to your UI/Caller
    public record PicklistSummary(string PicklistId, int OptionCount);

    // Represents the Picklist parent entity
    public sealed class Picklist
    {
        [JsonPropertyName("picklistId")]
        public string? PicklistId { get; set; }

        // We expand this to get the results array for counting
        [JsonPropertyName("picklistOptions")]
        public SapListWrapper<PicklistOption>? PicklistOptions { get; set; }
    }

    // Response wrapper for the Picklist query
    public sealed class PicklistResponse : ISapODataResponse<Picklist>
    {
        [JsonPropertyName("d")]
        public SapWrapper<Picklist> Data { get; set; } = new();

        [JsonIgnore]
        public bool HasResults => Data.HasResults;
    }
}
