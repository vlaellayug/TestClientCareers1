using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Ph.ContentApi.Controllers.ThemeSettings.Models;

/// <summary>
/// Request model for updating theme settings properties.
/// Supports partial updates - only include properties that need to be changed.
/// </summary>
public sealed class UpdateThemeSettingsRequest
{
    /// <summary>
    /// Dictionary of property aliases and their new values.
    /// Keys must be valid themeSettings property aliases (e.g., "primaryColor", "bodyFont").
    /// Values should be strings for colors/fonts, numbers for sizes, or booleans for toggles.
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "At least one property must be provided")]
    [JsonPropertyName("properties")]
    public Dictionary<string, object?> Properties { get; set; } = new();
}
