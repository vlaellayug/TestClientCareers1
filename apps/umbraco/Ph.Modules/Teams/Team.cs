using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Teams
{
    /// <summary>
    /// Represents a job Sector department content page that is used to provide "friendly" description of the department
    /// </summary>
    public class Team : JobCategoriesBase
    {
        public Team(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the associated ATS sub team name(s) that have been selected
        /// </summary>
        public override IEnumerable<string> AssociatedCategories => this.Value<IEnumerable<string>>("associatedSubTeams")?.Where(x => !string.IsNullOrEmpty(x)) ?? [];

        /// <summary>
        /// Gets the associated ATS team name(s) that have been selected
        /// </summary>
        public override IEnumerable<string> AssociatedParentCategories => this.Value<IEnumerable<string>>("associatedTeams")?.Where(x => !string.IsNullOrEmpty(x)) ?? [];

        /// <summary>
        /// Gets any images from the team mast images repo (which are then added to related jobs as the mast image)
        /// </summary>
        public IEnumerable<MediaWithCrops> MastImages => this.Value<IEnumerable<MediaWithCrops>>("mastImages") ?? [];

        /// <inheritdoc />
        public override MediaWithCrops? Image => base.Image;
    }
}
