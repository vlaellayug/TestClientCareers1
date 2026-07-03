using System.Text.Json.Serialization;
using Ph.BasePackage.Core;

namespace Ph.Ats.Workday.Models
{
    /// <summary>
    /// Represents a model of the job data that is imported from Workday datasource
    /// </summary>
    /// <remarks>
    /// Change the fields to match the data you get from the ATS
    /// </remarks>
    public sealed class WorkdayImportModel : INewContent
    {
        /// <summary>
        /// The unique identifier
        /// </summary>
        public string Identifier => Reference;

        /// <summary>
        /// The reference eg. R0012345
        /// </summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// The job title
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// The composite locations
        /// </summary>
        public List<WorkdayLocation> Locations { get; set; } = new List<WorkdayLocation>();

        /// <summary>
        /// The main job description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The job family (category, department or team)
        /// </summary>
        public string? JobFamilyGroup { get; set; }

        /// <summary>
        /// Gets the remote working type
        /// </summary>
        public string? WorkType { get; set; }

        /// <summary>
        /// The contract type
        /// </summary>
        public string? ContractType { get; set; }

        public string? PayType { get; set; }

        public string? JobType { get; set; }

        /// <summary>
        /// Note we ignore dates when hashing as they are so volatile
        /// </summary>
        [JsonIgnore]
        public DateTime? DisplayDate { get; set; }

        public string? ApplicationUrl { get; set; }

        public string? LanguageName { get; set; }

        public string? LanguageCode { get; set; }

        public bool Remote { get; set; }

        public bool IsDeleted => false;

        public override string ToString()
        {
            return $"{Reference}: {Title}";
        }
    }
}
