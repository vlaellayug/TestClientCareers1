using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents the Job Data Settings where the client can add additional data
    /// </summary>
    public sealed class JobDataSettings : PublishedContentModel
    {
        public JobDataSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the list of teams added by client
        /// </summary>
        public IEnumerable<string> Teams => this.Value<IEnumerable<string>>("teams", fallback: Fallback.ToLanguage) ?? [];

        /// <summary>
        /// Gets the list of sub teams added by client
        /// </summary>
        public IEnumerable<string> SubTeams => this.Value<IEnumerable<string>>("subteams", fallback: Fallback.ToLanguage) ?? [];

        /// <summary>
        /// Gets the list of locations added by client
        /// </summary>
        public IEnumerable<string> Locations => this.Value<IEnumerable<string>>("locations", fallback: Fallback.ToLanguage) ?? [];

        /// <summary>
        /// Gets the list of countrires added by client
        /// </summary>
        public IEnumerable<string> Countries => this.Value<IEnumerable<string>>("countries", fallback: Fallback.ToLanguage) ?? [];
    }
}
