using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Ph.BasePackage.Extensions;
using Ph.Examine.Searcher;
using Ph.Modules.Language;
using Ph.Modules.Services;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Events.Umbraco
{
    /// <summary>
    /// Service for working with calendar events
    /// </summary>
    public class EventsService : SearchableNodeService, IEventLookupsService
    {
        private readonly ISiteService siteService;
        private readonly ITagQuery tagQuery;
        private readonly IContentService contentService;
        private readonly IAppPolicyCache cache;
        public const string EventsTagGroup = "events"; // The tag group name for events
        private const string DateFilterValueFormat = "yyyy-MM"; // the date format for the date filter select value (be very careful if changing)

        public EventsService(ISiteService siteService, ITagQuery tagQuery, ILanguageSettings languageSettings, IPublishedContentQuery contentQuery, IExamineSearcher examineSearcher, AppCaches appCaches, IContentService contentService)
            : base(languageSettings, examineSearcher, contentQuery)
        {
            this.siteService = siteService;
            this.tagQuery = tagQuery;
            this.contentService = contentService;
            cache = appCaches.RuntimeCache;
            EventListingNode = this.siteService.GetEventsPage();
        }

        /// <summary>
        /// Gets the root event listing node
        /// </summary>
        public EventListing? EventListingNode { get; private set; }

        /// <summary>
        /// Gets whether an event listing node has been set
        /// </summary>
        [MemberNotNullWhen(true, nameof(EventListingNode))]
        public bool HasEventListingNode => EventListingNode != null;

        /// <summary>
        /// Gets all events, unordered, including expired events
        /// </summary>
        public IEnumerable<EventPost> GetAllEvents(string? culture = null)
        {
            return EventListingNode?.Descendants<EventPost>(culture) ?? [];
        }

        /// <summary>
        /// Gets all events that are currently running (ie. not expired) in date order
        /// </summary>
        public IEnumerable<EventPost> GetRunningEvents(string? culture = null)
        {
            string cacheKey = "EventsService.RunningEvents" + (culture ?? string.Empty);
            return cache.GetUmbracoCacheItem(cacheKey, () => GetCurrentEvents(culture)) ?? [];

            IEnumerable<EventPost> GetCurrentEvents(string? culture)
            {
                var allEvents = GetAllEvents(culture);
                return GetAllEvents(culture).Where(x => x.IsActive(DateTime.Today)).OrderBy(x => x.StartDate).ToArray();
            }
        }

        /// <summary>
        /// Searches running events based on the specified criteria
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <param name="date">The optional date formatted as <see cref="DateFilterValueFormat"/></param>
        /// <param name="categories">The optional tags to filter by</param>
        /// <param name="location">Optional location name to filter by</param>
        /// <param name="searchTerm">The optional search term</param>
        /// <returns>A list of running events that match the criteria</returns>
        public IEnumerable<EventPost> SearchEvents(string? culture = null, string? date = null, IEnumerable<string>? categories = null, string? location = null, string? searchTerm = null)
        {
            IEnumerable<EventPost>? events = null;

            if (!string.IsNullOrWhiteSpace(searchTerm) && HasEventListingNode)
            {
                events = SearchNodesUsingExamine<EventPost>(EventListingNode.Id, "event", searchTerm, culture);
            }

            if (categories != null)
            {
                categories = categories.Where(t => !string.IsNullOrWhiteSpace(t)).Take(10); // will limit to 10 tags just to avoid any potential issues with malicious requests

                IEnumerable<IPublishedContent> query = [];

                foreach (var tag in categories)
                {
                    if (languageSettings != null && languageSettings.IsMultiCulture)
                    {
                        query = query.Union(tagQuery.GetContentByTag(tag, EventsTagGroup, culture));
                    }
                    else
                    {
                        query = query.Union(tagQuery.GetContentByTag(tag, EventsTagGroup, languageSettings?.DefaultCulture));
                    }
                }

                events = query.Where(p => p.Parent?.Id == EventListingNode?.Id).Cast<EventPost>();
            }

            if (events != null)
            {
                events = events.Where(x => x.IsActive(DateTime.Today)); // filter out expired events
            }

            events ??= GetRunningEvents(culture);

            if (!string.IsNullOrEmpty(date))
            {
                events = events.Where(x => x.StartDate.ToString(DateFilterValueFormat) == date || x.EndDate.HasValue && x.EndDate.Value.ToString(DateFilterValueFormat) == date);
            }

            if (!string.IsNullOrEmpty(location))
            {
                events = events.Where(x => x.Location.Equals(location, StringComparison.OrdinalIgnoreCase));
            }

            return events;
        }

        /// <summary>
        /// Gets all tags, ordered by text
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <returns>A list of all tags</returns>
        public IEnumerable<TagModel?> GetAllTagCategories(string? culture = null)
        {
            string cacheKey = "EventsService.TagFilters" + (culture ?? string.Empty);
            return cache.GetUmbracoCacheItem(cacheKey, () => GetFilters(culture)) ?? [];

            IEnumerable<TagModel?> GetFilters(string? culture)
            {
                var tags = tagQuery.GetAllContentTags(group: EventsTagGroup, culture: culture)?.OrderBy(x => x?.Text).WhereNotNull(); // get by culture

                if (tags == null || !tags.Any())
                {
                    tags = tagQuery.GetAllContentTags(group: EventsTagGroup, culture: null)?.OrderBy(x => x?.Text).WhereNotNull(); // if none found, get by invariant culture
                }

                return tags ?? [];
            }
        }

        /// <summary>
        /// Gets a distinct list of data filters for the events
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <returns>A dictionary where the key is the readable month and year and the value is the same but in a consistent machine readable format</returns>
        public Dictionary<string, string> GetDateFilters(string? culture = null)
        {
            string cacheKey = "EventsService.DateFilters" + (culture ?? string.Empty);
            return cache.GetUmbracoCacheItem(cacheKey, () => GetFilters(culture)) ?? [];

            Dictionary<string, string> GetFilters(string? culture)
            {
                var events = GetRunningEvents(culture);

                CultureInfo cultureInfo = culture != null ? new CultureInfo(culture) : CultureInfo.CurrentCulture;

                var filters = events.GroupBy(e => new { e.StartDate.Year, e.StartDate.Month })
                    .Select(g =>
                    {
                        // Use the first day of the month to format the date strings
                        var date = new DateTime(g.Key.Year, g.Key.Month, 1);
                        return new
                        {
                            Key = date.ToString("MMMM yyyy", cultureInfo), // e.g. "March 2025"
                            Value = date.ToString(DateFilterValueFormat, CultureInfo.InvariantCulture) // e.g. "2025-03"
                        };
                    })
                    .OrderBy(x => x.Value)
                    .ToDictionary(x => x.Key, x => x.Value);

                return filters;
            }
        }

        /// <summary>
        /// Gets a disinct list of location filters for the events
        /// </summary>
        /// <param name="culture">The current culture</param>
        /// <returns>A list of location names</returns>
        public List<string> GetLocationFilters(string? culture = null)
        {
            string cacheKey = "EventsService.LocationFilters" + (culture ?? string.Empty);
            return cache.GetUmbracoCacheItem(cacheKey, () => GetFilters(culture)) ?? [];

            List<string> GetFilters(string? culture)
            {
                var events = GetRunningEvents(culture);

                var locations = events.Select(e => e.Location).Distinct().Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()).OrderBy(l => l).ToList();

                return locations;
            }
        }

        /// <summary>
        /// Gets any posts related to this post
        /// </summary>
        /// <param name="post">The post</param>
        /// <param name="max">The maximum posts to fetch</param>
        /// <param name="culture">The current culture</param>
        /// <returns>A list of related posts</returns>
        public List<EventPost> GetRelatedEventsFor(EventPost post, int max, string? culture = null)
        {
            var related = (post.Value<IEnumerable<IPublishedContent>>("relatedEvents")?.Cast<EventPost>() ?? []).ToList();

            if (related.Count > 0)
            {
                return related;
            }

            return GetRunningEvents(culture).Where(p => p.Id != post.Id)
                    .OrderByDescending(p => p.CalculateSimilarityIndex(post, tagQuery, culture)).ThenByDescending(p => p.StartDate)
                    .Take(max).ToList();
        }

        /// <summary>
        /// Determines if an event has expired based on the supplied dates.
        /// </summary>
        /// <param name="startDate">The event start date</param>
        /// <param name="endDate">The optional event end date</param>
        /// <param name="checkDate">The date to check against</param>
        /// <returns>True or false</returns>
        public static bool CheckHasExpired(DateTime startDate, DateTime? endDate, DateTime checkDate)
        {
            if (startDate > checkDate)
                return false; // Event hasn't started yet

            if (endDate.HasValue && endDate.Value != DateTime.MinValue)
            {
                // Expired if the check date is after the EndDate
                return checkDate > endDate.Value;
            }
            else
            {
                // No EndDate: expired if the check date is after the StartDate
                return checkDate > startDate;
            }
        }

        public Task<EventLookupsResponse> GetEventLookupsAsync(string? culture = null)
        {
            var response = new EventLookupsResponse
            {
                Categories = GetAllTagCategories(culture).Select(t => t?.Text ?? string.Empty).ToDictionary(x => x),
                Dates = GetDateFilters(culture),
                Locations = GetLocationFilters(culture).ToDictionary(x => x)
            };

            return Task.FromResult(response);
        }
    }
}
