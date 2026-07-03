using Examine;
using Examine.Search;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Used for searching an Umbraco Examine index
    /// </summary>
    public sealed class ExamineSearcher : IExamineSearcher
    {
        /// <summary>
        /// Instantiates the searcher with defaults ie. searching just content
        /// </summary>
        public ExamineSearcher(IExamineManager examineManager, IQueryBuilder queryBuilder)
        {
            this.ExamineManager = examineManager ?? throw new ArgumentNullException(nameof(examineManager));
            this.QueryBuilder = queryBuilder ?? throw new ArgumentNullException(nameof(queryBuilder));
            this.AliasesToSearch = [];
            this.AliasesToIgnore = [];
            this.IndexType = IndexType.Content;
        }

        /// <summary>
        /// Gets the examine manager
        /// </summary>
        public IExamineManager ExamineManager { get; private set; }

        /// <summary>
        /// Gets the class used to build the search query
        /// </summary>
        public IQueryBuilder QueryBuilder { get; private set; }

        /// <summary>
        /// Gets the fields to be searched
        /// </summary>
        public IEnumerable<ISearchField> FieldsToSearch { get; private set; } = [];

        /// <summary>
        /// Gets the base search provider being used to perform the search
        /// </summary>
        public ISearcher? SearchProvider { get; private set; }

        /// <summary>
        /// Gets or sets the ID of the node to start searching from.
        /// If not set searches all nodes.
        /// </summary>
        public int? StartNodeId { get; set; }

        /// <summary>
        /// Gets or sets the type of index to search (eg. Content, Media, All)
        /// </summary>
        public IndexType IndexType { get; set; }

        /// <summary>
        /// Gets or sets a date range to search between
        /// </summary>
        //public DateRange DateRangeToSearch { get; set; }

        /// <summary>
        /// Get or adds to a "white list" of nodeType aliases to specifically include in the search (none means search all nodes)
        /// </summary>
        public List<string> AliasesToSearch { get; }

        /// <summary>
        /// Get or adds to a "black list" of nodeType aliases to ignore in the search
        /// </summary>
        public List<string> AliasesToIgnore { get; }

        /// <summary>
        /// Searchers the examine index using the specified searcher
        /// </summary>
        /// <param name="searchPhrase">The phrase to search for</param>
        /// <param name="fieldsToSearch">The fields to search</param>
        /// <param name="searcher">The search provider for the index to be searched</param>
        /// <param name="culture">The culture if multilingual</param>
        /// <param name="maxResults">The maximum results to return (defaults to 500)</param>
        /// <param name="ignoreDocumentsWithNoTemplate">Whether to not search document types that have no template (default is true)</param>
        /// <returns>A list of results</returns>
        public ExamineSearchResults Search(string searchPhrase, IEnumerable<ISearchField> fieldsToSearch, ISearcher searcher, string? culture = null, int maxResults = 500, bool ignoreDocumentsWithNoTemplate = true)
        {
            this.SearchProvider = searcher ?? throw new ArgumentNullException(nameof(searcher));

            try
            {
                this.QueryBuilder.StartNodeId = this.StartNodeId;
                this.QueryBuilder.IndexType = this.IndexType;
                this.QueryBuilder.IgnoreDocumentsWithNoTemplate = ignoreDocumentsWithNoTemplate;

                //this.QueryBuilder.DateRangeToSearch = this.DateRangeToSearch;

                if (this.AliasesToSearch != null)
                {
                    this.QueryBuilder.AliasesToSearch.AddRange(this.AliasesToSearch);
                }

                if (this.AliasesToIgnore != null)
                {
                    this.QueryBuilder.AliasesToIgnore.AddRange(this.AliasesToIgnore);
                }


                string query = this.QueryBuilder.BuildQuery(searchPhrase, fieldsToSearch, culture);

                if (string.IsNullOrEmpty(query))
                {
                    return new ExamineSearchResults(this.QueryBuilder)
                    {
                        ErrorMessages = ["Your search query when stripped of special characters was empty and could not be performed."]
                    };
                }

                var options = new QueryOptions(0, take: maxResults);

                var baseResults = SearchProvider.CreateQuery().NativeQuery(query.ToString()).Execute(options);

                var examineResults = new ExamineSearchResults(baseResults, this.QueryBuilder)
                {
                    SearchPhrase = searchPhrase,
                    RawQuery = query
                };

                return examineResults;
            }
            catch (ArgumentException ex)
            {
                return new ExamineSearchResults(this.QueryBuilder)
                {
                    ErrorMessages = [ex.Message]
                };
            }
        }

        /// <summary>
        /// Perform a search of the examine index using the specified Examine index
        /// </summary>
        /// <param name="searchPhrase">The phrase to search for</param>
        /// <param name="fieldsToSearch">The fields to search</param>
        /// <param name="indexName">The index name to search</param>
        /// <param name="culture">The culture if multilingual</param>
        /// <param name="maxResults">The maximum results to return (defaults to 500)</param>
        /// <param name="ignoreDocumentsWithNoTemplate">Whether to not search document types that have no template (default is true)</param>
        /// <returns>An ExamineSearchResults object containing the results and other useful info</returns>
        public ExamineSearchResults Search(string searchPhrase, IEnumerable<ISearchField> fieldsToSearch, string indexName, string? culture = null, int maxResults = 500, bool ignoreDocumentsWithNoTemplate = true)
        {
            if (this.ExamineManager.TryGetIndex(indexName, out IIndex index))
            {
                return this.Search(searchPhrase, fieldsToSearch, index.Searcher, culture, maxResults, ignoreDocumentsWithNoTemplate);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(indexName), $"The index called '{indexName}' doesn't exist.");
            }
        }
    }
}