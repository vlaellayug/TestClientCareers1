using System.Text.Json.Serialization;
using Ph.BasePackage.Core;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.CompositeAts
{
    /// <summary>
    /// Represents the normalised model that all ATS models are mapped to
    /// </summary>
    public class CompositeImportModel : INewContent
    {
        /// <summary>
        /// The unique identifier
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// The reference eg. R0012345
        /// </summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// The job title
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets the name of the ATS the data came from
        /// </summary>
        public string AtsName { get; set; } = string.Empty;

        /// <summary>
        /// The composite locations
        /// </summary>
        public List<AzureJobLocation> Locations { get; set; } = new List<AzureJobLocation>();

        /// <summary>
        /// The main job description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The job teams / category
        /// </summary>
        public List<string> Teams { get; set; } = new List<string>();

        /// <summary>
        /// Gets the remote working type
        /// </summary>
        public string? WorkType { get; set; }

        /// <summary>
        /// The contract type
        /// </summary>
        public string? ContractType { get; set; }

        public AzureJobSalary? Salary { get; set; }

        /// <summary>
        /// Note we ignore dates when hashing as they are so volatile
        /// </summary>
        [JsonIgnore]
        public DateTime? DisplayDate { get; set; }

        /// <summary>
        /// The external application URL
        /// </summary>
        public string? ApplicationUrl { get; set; }

        /// <summary>
        /// Whether the job is remote
        /// </summary>
        public bool Remote { get; set; }

        [JsonIgnore]
        public bool IsDeleted => false;

        public override string ToString()
        {
            return $"{Reference}: {Title}";
        }
    }
}
