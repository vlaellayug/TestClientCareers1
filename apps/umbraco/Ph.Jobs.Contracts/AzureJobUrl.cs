using Azure.Search.Documents.Indexes;
using Ph.BasePackage.Core;

namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Represents the URL for an Azure Job Vacancy
    /// </summary>
    public sealed class AzureJobUrl : IJobUrl
    {
        public AzureJobUrl()
        {
        }

        /// <summary>
        /// Create a new instance from an existing IJobUrl
        /// </summary>
        /// <param name="other">The URL to copy</param>
        public AzureJobUrl(IJobUrl other)
        {
            this.Culture = other.Culture;
            this.Url = other.Url;
            this.IsDefault = other.IsDefault;
        }

        /// <summary>
        /// Gets the URL culture
        /// </summary>
        [SimpleField()]
        public string? Culture { get; set; }

        /// <summary>
        /// Gets the relative URL
        /// </summary>
        [SimpleField()]
        public string Url { get; set; } = "#";

        /// <summary>
        /// Gets whether this is the default URL (based on default language)
        /// </summary>
        [SimpleField()]
        public bool IsDefault { get; set; }

        /// <summary>
        /// Checks whether the URL isn't empty or just #
        /// </summary>
        public bool HasUrl() => !string.IsNullOrWhiteSpace(this.Url) && this.Url != "#";

        public override string ToString() => $"{Url} ({Culture}) [{IsDefault}]";
    }
}
