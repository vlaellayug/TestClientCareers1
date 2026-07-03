using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model of the Greenhouse job data
    /// </summary>
    public class GreenhouseJob : INewContent
    {
        [JsonPropertyName("absolute_url")]
        public string AbsoluteUrl { get; set; } = string.Empty;

        /// <summary>
        /// Prospect posts include a null value for internal_job_id
        /// </summary>
        [JsonPropertyName("internal_job_id")]
        public long? InternalJobId { get; set; }

        [JsonPropertyName("location")]
        public Location? Location { get; set; }

        [JsonPropertyName("metadata")]
        public IEnumerable<Metadata> Metadata { get; set; } = [];

        /// <summary>
        /// The main job ID
        /// </summary>
        [JsonPropertyName("id")]
        public required long Id { get; set; }

        [JsonPropertyName("requisition_id")]
        public string RequisitionId { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("company_name")]
        public string CompanyName { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Used to flag whether application require education information
        /// </summary>
        [JsonPropertyName("education")]
        public string Education { get; set; } = string.Empty;

        /// <summary>
        /// Used to flag whether application require employment information
        /// </summary>
        [JsonPropertyName("employment")]
        public string Employment { get; set; } = string.Empty;

        [JsonPropertyName("departments")]
        public IEnumerable<Department> Departments { get; set; } = [];

        [JsonPropertyName("offices")]
        public IEnumerable<Office> Offices { get; set; } = [];

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedDate { get; set; }

        [JsonPropertyName("first_published")]
        public DateTime FirstPublished { get; set; }

        [JsonIgnore]
        public List<OfficeLocation> OfficeLocations { get; set; } = [];

        [JsonPropertyName("compliance")]
        public List<Compliance> Compliance { get; set; } = [];

        public bool HasComplianceQuestions => this.Compliance != null && this.Compliance.Count > 0;

        [JsonPropertyName("demographic_questions")]
        public DemographicQuestions? DemographicQuestions { get; set; }

        [JsonPropertyName("questions")]
        public List<Question> Questions { get; set; } = [];

        public bool HasQuestions => this.Questions != null && this.Questions.Count > 0;

        [JsonPropertyName("location_questions")]
        public List<Question> LocationQuestions { get; set; } = [];

        public bool HasLocationQuestions => this.LocationQuestions != null && this.LocationQuestions.Count > 0;

        [JsonPropertyName("data_compliance")]
        public List<DataCompliance>? DataCompliance { get; set; }

        public string LocationFormatted()
        {
            var parts = this.Location?.Name.Split('|');

            if (parts != null && parts.Length > 1)
            {
                return parts[0];
            }

            return this.Location?.Name ?? "No stated";
        }

        public string Identifier => this.Id.ToString();

        public bool IsDeleted => false;

        public override string ToString() => $"{Title} ({Id})";
    }
}
