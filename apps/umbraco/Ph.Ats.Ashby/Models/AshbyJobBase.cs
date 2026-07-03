using System.Text.Json.Serialization;

namespace Ph.Ats.Ashby.Models
{
    /// <summary>
    /// Properties common to both <see cref="AshbyJob"/> (full posting from <c>jobPosting.info</c>)
    /// and <see cref="AshbyJobPosting"/> (summary from <c>jobPosting.list</c>).
    /// </summary>
    public abstract class AshbyJobBase
    {
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("jobId")]
        public string? JobId { get; set; }

        [JsonPropertyName("departmentName")]
        public string? DepartmentName { get; set; }

        [JsonPropertyName("teamName")]
        public string? TeamName { get; set; }

        [JsonPropertyName("locationName")]
        public string? LocationName { get; set; }

        [JsonPropertyName("workplaceType")]
        public string? WorkplaceType { get; set; }

        [JsonPropertyName("employmentType")]
        public string? EmploymentType { get; set; }

        [JsonPropertyName("isListed")]
        public bool IsListed { get; set; }

        [JsonPropertyName("publishedDate")]
        public DateTime? PublishedDate { get; set; }

        [JsonPropertyName("applicationDeadline")]
        public string? ApplicationDeadline { get; set; }

        [JsonPropertyName("externalLink")]
        public string? ExternalLink { get; set; }

        [JsonPropertyName("applyLink")]
        public string? ApplyLink { get; set; }

        [JsonPropertyName("locationIds")]
        public AshbyLocationIds? LocationIds { get; set; }

        [JsonPropertyName("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        public override string ToString() => $"{Title} ({Id})";
    }
}
