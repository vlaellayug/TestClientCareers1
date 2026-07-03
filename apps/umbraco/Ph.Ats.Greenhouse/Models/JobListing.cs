using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores the listing of job data
    /// </summary>
    public class JobListing
    {
        [JsonPropertyName("jobs")]
        public IEnumerable<GreenhouseJob> Jobs { get; set; } = [];

        [MemberNotNullWhen(returnValue: true, nameof(Jobs))]
        public bool HasJobs => Jobs != null && Jobs.Any();

        [JsonPropertyName("meta")]
        public Meta Meta { get; set; } = new Meta();
    }
}