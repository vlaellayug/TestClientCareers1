namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Represents a query builder to be used by the search
    /// </summary>
    public interface IQueryBuilder
    {
        List<string> AliasesToIgnore { get; }

        List<string> AliasesToSearch { get; }

        DateRange? DateRangeToSearch { get; set; }

        string DoNotIndexProperty { get; set; }

        bool IgnoreDocumentsWithNoTemplate { get; set; }

        IndexType IndexType { get; set; }

        int? StartNodeId { get; set; }

        string BuildQuery(string searchPhrase, IEnumerable<ISearchField> fieldsToSearch, string? culture = null);
    }
}