using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts;
using Ph.Modules.Extensions;
using Ph.Modules.Services;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that displays selected teams
    /// </summary>
    [PublishedModel("blockTeams")]
    public sealed class FeaturedTeamsBlock : IntroTextBlockBase, IPopulatableContent
    {
        public FeaturedTeamsBlock(BlockListItemExtended block) : base(block)
        {
            Teams = this.ToContentOf<Team>("teams").Select(x => new TeamSummary(x));
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the featured teams block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();

            TeamListingPage = siteService.GetTeamsPage();

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the selected team pages
        /// </summary>
        public IEnumerable<TeamSummary> Teams { get; set; } = [];

        /// <summary>
        /// Gets the team listing page
        /// </summary>
        [JsonIgnore]
        public TeamListing? TeamListingPage { get; set; }

        public string? TeamListingUrl => this.TeamListingPage?.Url();

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        public override string? ContentAlignment => this.Content.Value<string>(PhConstants.Content.ContentAlignment) ?? PhConstants.Content.Left;
    }
}