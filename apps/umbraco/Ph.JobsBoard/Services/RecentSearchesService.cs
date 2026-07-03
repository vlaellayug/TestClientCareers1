using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Services for storing and recalling recently made keyword job searches
    /// </summary>
    public sealed class RecentSearchesService
    {
        private const string SessionKey = "PhCreative.RecentSearches";
        private const int MaxSearches = 3;
        private readonly ISession session;

        /// <summary>
        /// Instantiate the service with a reference to Session
        /// </summary>
        /// <param name="session">The session state</param>
        public RecentSearchesService(ISession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>
        /// Adds a search criteria to the list of recent searches (but only if it has a search term)
        /// </summary>
        /// <param name="criteria">The search criteria to add</param>
        public async Task AddSearchAsync(JobSearchCriteria criteria, CancellationToken cancellationToken = default)
        {
            if (criteria == null || (string.IsNullOrWhiteSpace(criteria.SearchTerm) && string.IsNullOrWhiteSpace(criteria.UserLocation)) && !criteria.Location.Any())
            {
                return;
            }

            string name = string.Format("{0} {1} {2}", criteria.SearchTerm, criteria.UserLocation, string.Join(", ", criteria.Location));

            string qs = criteria.ToQueryString();

            var recentSearches = await session.GetObjectAsync<List<KeyValuePair<string, string>>>(SessionKey, cancellationToken: cancellationToken) ?? [];

            if (recentSearches.Any(x => x.Key == name))
            {
                return;
            }

            recentSearches.Add(new KeyValuePair<string, string>(name, qs));

            recentSearches = recentSearches.TakeLast(MaxSearches).ToList();

            await session.SetObjectAsync(SessionKey, recentSearches, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets a list of recently made keyword job searches (key is search term, value is search querystring)
        /// </summary>
        /// <returns>The list of search queries</returns>
        public async Task<List<KeyValuePair<string, string>>> GetSearchesAsync(CancellationToken cancellationToken = default)
        {
            var recentSearches = await session.GetObjectAsync<List<KeyValuePair<string, string>>>(SessionKey, cancellationToken: cancellationToken) ?? [];

            return recentSearches;
        }
    }
}
