using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// Subset of the <c>application.list</c> response used to populate the Vacancies dashboard.
    /// Only the fields needed to project to <see cref="Ph.BasePackage.Models.JobApplication"/> are modelled.
    /// </summary>
    public sealed class AshbyApplicationListItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("createdAt")]
        public DateTime? CreatedAt { get; set; }

        [JsonPropertyName("updatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [JsonPropertyName("candidate")]
        public AshbyApplicationCandidate? Candidate { get; set; }

        [JsonPropertyName("job")]
        public AshbyApplicationJob? Job { get; set; }
    }

    public sealed class AshbyApplicationCandidate
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("primaryEmailAddress")]
        public AshbyApplicationEmail? PrimaryEmailAddress { get; set; }
    }

    public sealed class AshbyApplicationEmail
    {
        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    public sealed class AshbyApplicationJob
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string? Title { get; set; }
    }
}
