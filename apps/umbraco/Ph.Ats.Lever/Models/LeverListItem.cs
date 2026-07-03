using System.Text.Json.Serialization;

namespace Ph.Ats.Lever.Models
{
    /// <summary>
    /// Represents the list of job properties in Lever
    /// </summary>
    public class LeverListItem
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        public override string ToString() => Text;
    }
}
