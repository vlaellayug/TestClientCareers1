using System.Text.Json.Serialization;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Ph.BasePackage.Core;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// This represents the full job vacancy record to be stored in the Azure search index
    /// </summary>
    /// <remarks>
    /// All fields in here will be indexed, unless explicitly ignored
    /// </remarks>
    public class AzureJob : AzureJobResult, INewContent
    {
        /// <summary>
        /// Gets the main job description
        /// </summary>
        [SearchableField(SynonymMapNames = [SearchConstants.DefaultSynonymMapName])]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets the Spanish language version of the job description.
        /// Searchable with the Spanish analyzer so language stemming works on the detail
        /// page's full-text body. Lives on <see cref="AzureJob"/> rather than
        /// <see cref="AzureJobResult"/> because descriptions are only rendered on the
        /// detail page, not in search result cards.
        /// </summary>
        /// <remarks>This should be removed if not needed before index creation</remarks>
        [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EsMicrosoft)]
        public string Description_Es { get; set; } = string.Empty;

        /// <summary>
        /// Used to store any additional text that is searchable but not displayed
        /// </summary>
        [SearchableField()]
        public string? AdditionalText { get; set; }

        /// <summary>
        /// Gets the external Application URL, if set
        /// </summary>
        [SimpleField()]
        public string? ApplicationUrl { get; set; }

        /// <summary>
        /// Gets the unique hash for this job based on the content
        /// </summary>
        [SimpleField()]
        public string Hash { get; set; } = string.Empty;

        /// <summary>
        /// Source-side last-modified timestamp captured from the ATS summary response at the last successful import.
        /// Used by the summary-skip optimization to determine whether a job's detail must be re-fetched: when the
        /// next import's summary returns an unchanged value, the detail call is skipped. <c>null</c> for jobs
        /// imported before this field was introduced or for ATS providers that don't expose a modified timestamp.
        /// </summary>
        [SimpleField(IsFilterable = true)]
        public DateTimeOffset? SourceUpdatedAt { get; set; }

        /// <summary>
        /// Gets the job salary currency data, if set
        /// </summary>
        [SimpleField()]
        public AzureJobSalary? Salary { get; set; }

        /// <summary>
        /// Computed value used in comparisons with IEquitable
        /// </summary>
        [JsonIgnore]
        public string Identifier => this.Id;

        /// <summary>
        /// When a job is marked as deleted, which is not really possible
        /// </summary>
        [JsonIgnore]
        public bool IsDeleted { get; set; } = false;

        /// <summary>
        /// Used to hold raw JSON for any job screening questions
        /// </summary>
        [SimpleField()]
        public string? QuestionsRaw { get; set; }

        /// <summary>
        /// Gets an optional searchable summary of the job
        /// </summary>
        [SearchableField(SynonymMapNames = [SearchConstants.DefaultSynonymMapName])]
        public string? Summary { get; set; }

        /// <summary>
        /// Gets an optional searchable additional description field
        /// </summary>
        [SearchableField(SynonymMapNames = [SearchConstants.DefaultSynonymMapName])]
        public string? AdditionalDescription1 { get; set; }

        /// <summary>
        /// Gets an optional non-searchable additional description field
        /// </summary>
        [SimpleField()]
        public string? AdditionalDescription2 { get; set; }

        /// <summary>
        /// Gets an optional non-searchable additional description field
        /// </summary>
        [SimpleField()]
        public string? AdditionalDescription3 { get; set; }

        /// <summary>
        /// Use this if there are multiple fields that makeup a job description. These are then all added to schema and XML feed.
        /// </summary>
        /// <returns>The full job description</returns>
        public string GetFullJobDescription()
        {
            string description = this.Description;

            if (!string.IsNullOrEmpty(this.AdditionalDescription1))
            {
                description += "\n" + this.AdditionalDescription1;
            }

            if (!string.IsNullOrEmpty(this.AdditionalDescription2))
            {
                description += "\n" + this.AdditionalDescription2;
            }

            if (!string.IsNullOrEmpty(this.AdditionalDescription3))
            {
                description += "\n" + this.AdditionalDescription3;
            }

            return description;
        }
    }
}
