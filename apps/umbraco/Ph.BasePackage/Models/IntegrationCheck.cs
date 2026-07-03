using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a check for an integration, such as Workday
    /// </summary>
    public sealed class IntegrationCheck
    {
        [JsonPropertyName("name")]
        [JsonProperty("name")]
        public required string Name { get; set; }

        [JsonPropertyName("status")]
        [JsonProperty("status")]
        public IntegrationStatus Status { get; set; } = IntegrationStatus.NotChecked;

        [JsonPropertyName("description")]
        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonPropertyName("message")]
        [JsonProperty("message")]
        public string? Message { get; set; }

        public override string ToString() =>  $"{Name}: {Status}";
    }

    /// <summary>
    /// Represents the status of an integration check.
    /// </summary>
    public enum IntegrationStatus
    {
        NotChecked,
        Success,
        Warning,
        Error,
        Info
    }
}
