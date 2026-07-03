using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Locations
{
    /// <summary>
    /// Represents a location detail page with jobs
    /// </summary>
    public sealed class Location : JobCategoriesBase
    {
        public Location(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
            : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the associated ATS location names that have been selected
        /// </summary>
        public override IEnumerable<string> AssociatedCategories => this.Value<IEnumerable<string>>("associatedLocations")?.Where(x => !string.IsNullOrEmpty(x)) ?? [];

        /// <summary>
        /// Gets the associated ATS countries
        /// </summary>
        public override IEnumerable<string> AssociatedParentCategories => this.Value<IEnumerable<string>>("associatedCountries")?.Where(x => !string.IsNullOrEmpty(x)) ?? [];
    }
}
