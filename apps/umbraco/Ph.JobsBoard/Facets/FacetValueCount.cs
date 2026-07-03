namespace Ph.JobsBoard.Facets
{
    /// <summary>
    /// Represents a facet value with its count from Azure Search
    /// </summary>
    public class FacetValueCount
    {
        public string Value { get; set; } = string.Empty;
        public long Count { get; set; }
    }
}
