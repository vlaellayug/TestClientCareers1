using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores location data
    /// </summary>
    public class Location
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        public override string ToString() => Name ?? "[Not Set]";
    }
}