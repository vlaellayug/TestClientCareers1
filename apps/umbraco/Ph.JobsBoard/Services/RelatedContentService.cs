using System.Collections.Immutable;
using Ph.BasePackage.Extensions;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using Ph.Modules.Locations;
using Ph.Modules.Services;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Used to get content from associated categories eg. give an ATS team category you can get associated <see cref="Team"/> page back.
    /// </summary>
    /// <remarks>
    /// Also <see cref="JobCategoryService"/> for getting jobs related to a category page
    /// </remarks>
    public sealed class RelatedContentService : IRelatedContentService
    {
        private readonly ISiteService siteService;
        private readonly AppCaches appCaches;
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IPublishedValueFallback publishedValueFallback;

        public RelatedContentService(ISiteService siteService, AppCaches appCaches, IUmbracoContextFactory umbracoContextFactory, IPublishedValueFallback publishedValueFallback)
        {
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            this.umbracoContextFactory = umbracoContextFactory ?? throw new ArgumentNullException(nameof(umbracoContextFactory));
            this.publishedValueFallback = publishedValueFallback ?? throw new ArgumentNullException(nameof(publishedValueFallback));
        }

        /// <summary>
        /// Given an ATS category name this returns the associated <see cref="Team"/> page, if present
        /// </summary>
        /// <param name="category">The ATS category</param>
        /// <returns>The Team page, or null if not found</returns>
        public Team? GetTeamPageFromCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return null;
            }

            var map = GetTeamMapping();

            if (map.TryGetValue(category, out var teamId))
            {
                using (var context = umbracoContextFactory.EnsureUmbracoContext())
                {
                    var content = context.UmbracoContext.Content?.GetById(teamId);

                    if (content != null)
                    {
                        return new Team(content, publishedValueFallback);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Given a list of ATS categories, returns a list of matching teams
        /// </summary>
        /// <param name="categories">The ATS categories</param>
        /// <returns>A list of matching team pages or an empty list if none found</returns>
        public Dictionary<string, Team?> GetTeamPagesFromCategories(IEnumerable<string> categories)
        {
            Dictionary<string, Team?> teamPages = [];

            if (categories == null || !categories.Any())
            {
                return teamPages;
            }

            var map = GetTeamMapping();

            using (var context = umbracoContextFactory.EnsureUmbracoContext())
            {
                foreach (var category in categories)
                {
                    if (map.TryGetValue(category, out var teamId))
                    {
                        var content = context.UmbracoContext.Content?.GetById(teamId);

                        if (content != null)
                        {
                            teamPages.TryAdd(category, new Team(content, publishedValueFallback));
                        }
                        else
                        {
                            teamPages.TryAdd(category, null);
                        }
                    }
                    else
                    {
                        teamPages.TryAdd(category, null);
                    }
                }
            }

            return teamPages;
        }

        /// <summary>
        /// Given an ATS location name this returns the associated <see cref="Location"/> page, if present
        /// </summary>
        /// <param name="category">The ATS location name</param>
        /// <returns>The Location page, or null if not found</returns>
        public Location? GetLocationPageFromCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return null;
            }

            var map = GetLocationMapping();

            if (map.TryGetValue(category, out var locationId))
            {
                using (var context = umbracoContextFactory.EnsureUmbracoContext())
                {
                    var content = context.UmbracoContext.Content?.GetById(locationId);

                    if (content != null)
                    {
                        return new Location(content, publishedValueFallback);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Given a list of ATS locations returns a list of matching teams
        /// </summary>
        /// <param name="categories">The ATS locations</param>
        /// <returns>A list of matching location pages or an empty list if none found</returns>
        public Dictionary<string, Location?> GetLocationPagesFromCategories(IEnumerable<string> categories)
        {
            Dictionary<string, Location?> locationPages = new();

            if (categories == null || !categories.Any())
            {
                return locationPages;
            }

            var map = GetLocationMapping();

            using (var context = umbracoContextFactory.EnsureUmbracoContext())
            {
                foreach (var category in categories)
                {
                    if (map.TryGetValue(category, out var locationId))
                    {
                        var content = context.UmbracoContext.Content?.GetById(locationId);

                        if (content != null)
                        {
                            locationPages.TryAdd(category, new Location(content, publishedValueFallback));
                        }
                        else
                        {
                            locationPages.TryAdd(category, null);
                        }
                    }
                    else
                    {
                        locationPages.TryAdd(category, null);
                    }
                }
            }

            return locationPages;
        }

        private ImmutableDictionary<string, int> GetTeamMapping()
        {
            return appCaches.RuntimeCache.GetUmbracoCacheItem("Ph.Team.Mapping", () => GetMapping<Team>(siteService.GetTeamsPage()), 30) ?? ImmutableDictionary<string, int>.Empty;
        }

        private ImmutableDictionary<string, int> GetLocationMapping()
        {
            return appCaches.RuntimeCache.GetUmbracoCacheItem("Ph.Location.Mapping", () => GetMapping<Location>(siteService.GetLocationsPage()), 30) ?? ImmutableDictionary<string, int>.Empty;
        }

        /// <summary>
        /// This creates a dictionary map with the key as the ATS name and the value as the Umbraco page ID
        /// </summary>
        /// <typeparam name="T">The page type</typeparam>
        /// <param name="folder">The page that houses the categories</param>
        /// <returns>A dictionary map</returns>
        private ImmutableDictionary<string, int>? GetMapping<T>(IPublishedContent? folder) where T : JobCategoriesBase
        {
            if (folder == null)
            {
                return ImmutableDictionary<string, int>.Empty;
            }

            using (var context = umbracoContextFactory.EnsureUmbracoContext())
            {
                var pages = folder.Descendants<T>()?.ToArray() ?? [];

                if (pages.Length == 0)
                {
                    return null;
                }

                var map = new Dictionary<string, int>(pages.Length);

                foreach (var page in pages.WhereNotNull())
                {
                    var associated = page.AssociatedCategories.Concat(page.AssociatedParentCategories).ToArray();

                    foreach (var value in associated)
                    {
                        if (!string.IsNullOrEmpty(value))
                        {
                            map.TryAdd(value, page.Id);
                        }
                    }
                }

                return map.ToImmutableDictionary();
            }
        }
    }
}
