using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks.Settings
{
    /// <summary>
    /// Block personalisation settings with locations and teams
    /// </summary>
    [PublishedModel("personalisationSettings")]
    public class PersonalisationSettings : PublishedElementModel
    {
        public PersonalisationSettings(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        ///<summary>
        /// Locations: Select location(s)
        ///</summary>
        public virtual IEnumerable<LocationSummary> PersonalisedLocations => this.Value<IEnumerable<IPublishedContent>>("personalisedLocations")?.Cast<Location>().Select(x => new LocationSummary(x)) ?? [];

        ///<summary>
        /// Strength: Strength of interest
        ///</summary>
        public virtual decimal PersonalisedStrength => this.Value<decimal>("personalisedStrength");

        ///<summary>
        /// Teams: Select team(s)
        ///</summary>
        public virtual IEnumerable<TeamSummary> PersonalisedTeams => this.Value<IEnumerable<IPublishedContent>>("personalisedTeams")?.Cast<Team>().Select(x => new TeamSummary(x)) ?? [];

        /// <summary>
        /// If checked, both team and location must match. 
        /// If not, either location or team matches
        /// </summary>
        public virtual bool Condition => this.Value<bool>("condition");
    }
}
