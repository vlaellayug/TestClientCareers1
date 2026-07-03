using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.Ats.Lever.Models
{
    /// <summary>
    /// Represents a job that is imported from Lever
    /// </summary>
    /// <remarks>
    /// See https://github.com/lever/postings-api#api-methods
    /// https://github.com/lever/postings-api/blob/master/README.md#get-a-specific-job-posting
    /// </remarks>
    public class LeverJob : INewContent
    {
        /// <summary>
        /// Unique job posting ID
        /// </summary>
        [JsonPropertyName("id")]
        public required string Id { get; set; }

        /// <summary>
        /// Job posting name
        /// </summary>
        [JsonPropertyName("text")]
        public required string Text { get; set; }

        /// <summary>
        /// Optional closing content for the job posting (as plaintext). This may be an empty string.
        /// </summary>
        [JsonPropertyName("additionalPlain")]
        public string? AdditionalPlain { get; set; }

        /// <summary>
        /// Optional closing content for the job posting (as styled HTML). This may be an empty string.
        /// </summary>
        [JsonPropertyName("additional")]
        public string? Additional { get; set; } = string.Empty;

        /// <summary>
        /// Object with location, commitment, team, department, and allLocations. 
        /// Note: primary posting location is represented by location, and also appears in the allLocations array.
        /// </summary>
        [JsonPropertyName("categories")]
        public LeverCategory? Categories { get; set; }

        /// <summary>
        /// The date the job was created in Unix time
        /// </summary>
        [JsonPropertyName("createdAt")]
        public long CreatedAt { get; set; }

        /// <summary>
        /// Combined job description opening and body (as plaintext).
        /// </summary>
        [JsonPropertyName("descriptionPlain")]
        public string DescriptionPlain { get; set; } = string.Empty;

        /// <summary>
        /// Job description body without opening (as styled HTML).
        /// </summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Job description opening (as styled HTML).
        /// </summary>
        [JsonPropertyName("opening")]
        public string Opening { get; set; } = string.Empty;

        /// <summary>
        /// Job description opening (as plaintext).
        /// </summary>
        [JsonPropertyName("openingPlain")]
        public string OpeningPlain { get; set; } = string.Empty;

        /// <summary>
        /// Job description body without opening (as styled HTML).
        /// </summary>
        [JsonPropertyName("descriptionBody")]
        public string DescriptionBody { get; set; } = string.Empty;

        /// <summary>
        /// Job description body without opening (as plaintext).
        /// </summary>
        [JsonPropertyName("descriptionBodyPlain")]
        public string DescriptionBodyPlain { get; set; } = string.Empty;

        /// <summary>
        /// Etra lists (such as requirements, benefits, etc.) from the job posting. This is a list of {text:NAME, content:"unstyled HTML of list elements"}
        /// </summary>
        [JsonPropertyName("lists")]
        public List<LeverListItem> Lists { get; set; } = [];

        /// <summary>
        /// A URL which points to Lever's hosted job posting page
        /// </summary>
        [JsonPropertyName("hostedUrl")]
        public string HostedUrl { get; set; } = string.Empty;

        /// <summary>
        /// A URL which points to Lever's hosted application form to apply to the job posting.
        /// </summary>
        [JsonPropertyName("applyUrl")]
        public string ApplyUrl { get; set; } = string.Empty;

        /// <summary>
        /// Describes the primary workplace environment for a job posting. May be one of unspecified, on-site, remote, or hybrid. Not filterable
        /// </summary>
        [JsonPropertyName("workplaceType")]
        public string WorkplaceType { get; set; } = string.Empty;

        /// <summary>
        /// An ISO 3166-1 alpha-2 code for a country / territory (or null to indicate an unknown country). This is not filterable.
        /// </summary>
        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        // These salary fields are not yet in any API I've seen, so just theoretical for now and may change

        /// <summary>
        /// Object with currency, interval, min, and max. This field is optional. In XML mode this field is parsed into a string.
        /// </summary>
        [JsonPropertyName("salaryRange")]
        public SalaryRange? SalaryRange { get; set; }

        /// <summary>
        /// Optional description for the Salary range (as styled HTML).
        /// </summary>
        [JsonPropertyName("salaryDescription")]
        public string? SalaryDescription { get; set; }

        /// <summary>
        /// Optional description for the Salary range (as plainText).
        /// </summary>
        [JsonPropertyName("salaryDescriptionPlain")]
        public string? SalaryDescriptionPlain { get; set; }

        /// <summary>
        /// Gets the reference for the job (which is the <see cref="Id"/> field)
        /// </summary>
        public string Reference => Id;

        /// <summary>
        /// Gets the job title (which is the <see cref="Text"/> field)
        /// </summary>
        public string Title => Text;

        /// <summary>
        /// Gets the unique identifier for the job (which is the <see cref="Id"/> field)
        /// </summary>
        public string Identifier => Id;

        public bool IsDeleted => false;

        public override string ToString()
        {
            return string.Format("{0}: {1}", Id, Text);
        }
    }
}

