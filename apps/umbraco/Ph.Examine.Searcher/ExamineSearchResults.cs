using Examine;
using System.Diagnostics.CodeAnalysis;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Represents a set of Examine Search Results
    /// </summary>
    public sealed class ExamineSearchResults
    {
        /// <summary>
        /// Creates a new instance from an <see cref="ISearchResults"/> collection
        /// </summary>
        /// <param name="searchResults">The search results to use</param>
        /// <param name="queryBuilder">The query builder used to generate the query</param>
        public ExamineSearchResults(ISearchResults searchResults, IQueryBuilder queryBuilder) : this(queryBuilder)
        {
            this.BaseSearchResults = searchResults ?? throw new ArgumentNullException(nameof(searchResults));
        }

        /// <summary>
        /// Prevents a default instance of the <see cref="ExamineSearchResults"/> class from being created.
        /// </summary>
        internal ExamineSearchResults(IQueryBuilder queryBuilder)
        {
            this.ErrorMessages = [];
            this.QueryBuilder = queryBuilder ?? throw new ArgumentNullException(nameof(queryBuilder));
        }

        /// <summary>
        /// Gets a boolean value indicating whether there are any results
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(BaseSearchResults))]
        public bool HasResults => BaseSearchResults != null && this.TotalResults > 0;

        /// <summary>
        /// Get the underlying <see cref="ISearchResults"/> returned by the search
        /// </summary>
        public ISearchResults BaseSearchResults { get; private set; } = EmptySearchResults.Instance;

        /// <summary>
        /// Get the search phrase used to return these results
        /// </summary>
        public string SearchPhrase { get; internal set; } = string.Empty;

        /// <summary>
        /// Get the query builder used to build up the search query
        /// </summary>
        public IQueryBuilder QueryBuilder { get; private set; }

        /// <summary>
        /// Get the raw Lucene query used to generate these results (for debugging)
        /// </summary>
        public string RawQuery { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the total number of results returned
        /// </summary>
        public long TotalResults => this.BaseSearchResults != null ? this.BaseSearchResults.TotalItemCount : 0;

        /// <summary>
        /// Gets the BaseSearchResults (ISearchResults) cast to LuceneEngine.SearchResults
        /// </summary>
        public IEnumerable<SearchResult> SearchResults => this.BaseSearchResults != null ? BaseSearchResults.Cast<SearchResult>() : [];

        /// <summary>
        /// Gets or sets any error messages
        /// </summary>
        public List<string> ErrorMessages { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether the search has errors.
        /// </summary>
        /// <value>
        /// <c>true</c> if this search has errors; otherwise, <c>false</c>.
        /// </value>
        [MemberNotNullWhen(returnValue: true, nameof(ErrorMessages))]
        public bool HasErrors => this.ErrorMessages != null && this.ErrorMessages.Count != 0;
    }
}