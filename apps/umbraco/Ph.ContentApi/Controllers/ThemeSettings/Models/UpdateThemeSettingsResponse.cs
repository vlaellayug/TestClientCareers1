using System.Text.Json.Serialization;

namespace Ph.ContentApi.Controllers.ThemeSettings.Models;

/// <summary>
/// Response model for theme settings update operations.
/// </summary>
public sealed class UpdateThemeSettingsResponse
{
    /// <summary>
    /// Indicates whether the update operation was successful.
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    /// <summary>
    /// A message describing the result of the operation.
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// The number of properties that were updated.
    /// </summary>
    [JsonPropertyName("updatedCount")]
    public int UpdatedCount { get; set; }

    /// <summary>
    /// List of property aliases that were successfully updated.
    /// </summary>
    [JsonPropertyName("updatedProperties")]
    public List<string> UpdatedProperties { get; set; } = [];

    /// <summary>
    /// List of validation errors for invalid property aliases.
    /// </summary>
    [JsonPropertyName("errors")]
    public List<string> Errors { get; set; } = [];
}
