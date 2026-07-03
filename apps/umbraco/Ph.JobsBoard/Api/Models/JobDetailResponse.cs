using Ph.Jobs.Contracts;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response model representing full job details
    /// Extends JobResult with additional detail fields
    /// </summary>
    public class JobDetailResponse : JobResult
    {
        /// <summary>
        /// Job description (HTML)
        /// </summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Job summary
        /// </summary>
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        /// <summary>
        /// External application URL
        /// </summary>
        [JsonPropertyName("applicationUrl")]
        public string? ApplicationUrl { get; set; }

        /// <summary>
        /// Salary information
        /// </summary>
        [JsonPropertyName("salary")]
        public JobSalary? Salary { get; set; }

        /// <summary>
        /// Additional description field 1
        /// </summary>
        [JsonPropertyName("additionalDescription1")]
        public string? AdditionalDescription1 { get; set; }

        /// <summary>
        /// Additional description field 2
        /// </summary>
        [JsonPropertyName("additionalDescription2")]
        public string? AdditionalDescription2 { get; set; }

        /// <summary>
        /// Additional description field 3
        /// </summary>
        [JsonPropertyName("additionalDescription3")]
        public string? AdditionalDescription3 { get; set; }

        /// <summary>
        /// Creates a JobDetailResponse from an AzureJob
        /// For detail views, we include ALL standard fields (no display config filtering)
        /// </summary>
        public static JobDetailResponse FromAzureJob(AzureJob job, string? culture)
        {
            var result = new JobDetailResponse
            {
                Id = job.Id,
                Title = job.Title,
                Url = job.Url(culture),
                Description = job.Description,
                Summary = job.Summary,
                ApplicationUrl = job.ApplicationUrl,
                Salary = JobSalary.FromJobSalary(job.Salary),
                AdditionalDescription1 = job.AdditionalDescription1,
                AdditionalDescription2 = job.AdditionalDescription2,
                AdditionalDescription3 = job.AdditionalDescription3,
                Fields = new Dictionary<string, JsonElement>()
            };

            // Add all standard fields to the dictionary (detail view shows everything)
            AddFieldIfNotNull(result.Fields, "reference", job.Reference);
            AddFieldIfNotNull(result.Fields, "teams", job.Teams);
            AddFieldIfNotNull(result.Fields, "locations", job.Locations?.Select(Models.JobLocation.FromJobLocation).ToList());
            AddFieldIfNotNull(result.Fields, "contractType", job.ContractType);
            AddFieldIfNotNull(result.Fields, "employmentType", job.EmploymentType);
            AddFieldIfNotNull(result.Fields, "workPattern", job.WorkPattern);
            AddFieldIfNotNull(result.Fields, "experienceLevel", job.ExperienceLevel);
            AddFieldIfNotNull(result.Fields, "company", job.Company);
            AddFieldIfNotNull(result.Fields, "remote", job.Remote);
            AddFieldIfNotNull(result.Fields, "displayDate", job.DisplayDate);
            AddFieldIfNotNull(result.Fields, "updateDate", job.UpdateDate);

            return result;
        }

        private static void AddFieldIfNotNull(Dictionary<string, JsonElement> fields, string key, object? value)
        {
            if (value != null)
            {
                fields[key] = JsonSerializer.SerializeToElement(value);
            }
        }
    }
}
