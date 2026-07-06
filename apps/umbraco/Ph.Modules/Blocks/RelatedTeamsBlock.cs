using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.Modules.Services;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// A block that displays selected teams
    /// </summary>
    [PublishedModel("blockRelatedTeams")]
    public sealed class RelatedTeamsBlock : IntroTextBlockBase, IPopulatableContent
    {
        public RelatedTeamsBlock(BlockListItemExtended block) : base(block)
        {
            OrderAlphabetically = this.Content.Value<bool>("orderAlphabetically");
            Personalise = this.Content.Value<bool>("personalise");
            ColumnLayout = block.Content.Value<int>("columnLayout", defaultValue: 2, fallback: Fallback.ToDefaultValue);
        }

        /// <summary>
        /// Gets the number of columns to be used for layout in the related teams block.
        /// </summary>
        public int ColumnLayout { get; private set; }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();
            var umbracoContextAccessor = serviceProvider.GetRequiredService<IUmbracoContextAccessor>();

            if (siteService != null && umbracoContextAccessor != null)
            {
                IEnumerable<Team> teams = [];

                var currentPage = umbracoContextAccessor.GetRequiredUmbracoContext()?.PublishedRequest?.PublishedContent;

                // If the current page is a team and has children we show those
                if (currentPage != null && currentPage.ChildrenCollection().Any(x => x.ContentType.Alias == "team"))
                {
                    teams = currentPage.Children<Team>() ?? []; ;
                }
                else // we show all top-level teams
                {
                    var teamListingPage = siteService.GetTeamsPage();

                    if (teamListingPage == null)
                    {
                        return Task.CompletedTask;
                    }

                    teams = teamListingPage.Children<Team>() ?? [];
                }

                if (OrderAlphabetically)
                {
                    teams = teams.OrderBy(x => x.Name);
                }

                Teams = teams.Select(x => new TeamSummary(x));
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the selected team pages
        /// </summary>
        public IEnumerable<TeamSummary> Teams { get; set; } = [];

        /// <summary>
        /// Get whether to order alphabetically when not personalised
        /// </summary>
        public bool OrderAlphabetically { get; set; }

        /// <summary>
        /// Get whether editor has selected to personalise this content (it doesn't mean it has been personalised yet)
        /// </summary>
        public bool Personalise { get; internal set; }

        /// <summary>
        /// Get the content alignment layout
        /// </summary>
        public override string? ContentAlignment => this.Content.Value<string>(PhConstants.Content.ContentAlignment) ?? PhConstants.Content.Left;
    }
}