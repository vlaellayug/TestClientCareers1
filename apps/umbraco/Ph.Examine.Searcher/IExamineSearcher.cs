using Examine;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Represents an examine index searcher
    /// </summary>
    public interface IExamineSearcher
    {
        /// <summary>
        /// Doc type aliases to ignore
        /// </summary>
        List<string> AliasesToIgnore { get; }

        /// <summary>
        /// A whitelist of aliases to be searched. Defaults to all if not set.
        /// </summary>
        List<string> AliasesToSearch { get; }

        /// <summary>
        /// Gets a reference to the Examine manager being used
        /// </summary>
        IExamineManager ExamineManager { get; }

        /// <summary>
        /// Gets the fields to be searched
        /// </summary>
        IEnumerable<ISearchField> FieldsToSearch { get; }

        /// <summary>
        /// Gets the index type to search
        /// </summary>
        IndexType IndexType { get; set; }

        /// <summary>
        /// Gets the builder used to construct the search query
        /// </summary>
        IQueryBuilder QueryBuilder { get; }

        /// <summary>
        /// Gets the Examine search provider to be used
        /// </summary>
        ISearcher? SearchProvider { get; }

        /// <summary>
        /// Gets or sets an optional Id of the node to search below
        /// </summary>
        int? StartNodeId { get; set; }

        /// <summary>
        /// Searchers the examine index using the specified searcher
        /// </summary>
        /// <param name="searchPhrase">The phrase to search for</param>
        /// <param name="fieldsToSearch">The fields to search</param>
        /// <param name="searcher">The search provider for the index to be searched</param>
        /// <param name="culture">The optional culture (required for multilingual)</param>
        /// <param name="maxResults">The maximum results to return (defaults to 500)</param>
        /// <param name="ignoreDocumentsWithNoTemplate">Whether to not search document types that have no template (default is true)</param>
        /// <returns>A list of results</returns>
        ExamineSearchResults Search(string searchPhrase, IEnumerable<ISearchField> fieldsToSearch, ISearcher searcher, string? culture = null, int maxResults = 500, bool ignoreDocumentsWithNoTemplate = true);

        /// <summary>
        /// Perform a search of the examine index using the specified Examine index
        /// </summary>
        /// <param name="searchPhrase">The phrase to search for</param>
        /// <param name="fieldsToSearch">The fields to search</param>
        /// <param name="indexName">The index name to search</param>
        /// <param name="culture">The optional culture (required for multilingual)</param>
        /// <param name="maxResults">The maximum results to return (defaults to 500)</param>
        /// <param name="ignoreDocumentsWithNoTemplate">Whether to not search document types that have no template (default is true)</param>
        /// <returns>An ExamineSearchResults object containing the results and other useful info</returns>
        ExamineSearchResults Search(string searchPhrase, IEnumerable<ISearchField> fieldsToSearch, string indexName, string? culture = null, int maxResults = 500, bool ignoreDocumentsWithNoTemplate = true);
    }
}