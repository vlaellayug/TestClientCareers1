namespace Ph.ContentApi.Controllers.Search
{
    public class SearchApiResponse
    {
        public long TotalResults { get; set; }
        public bool HasResults { get; set; }
        public List<SearchResultItem> Results { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }

    public class SearchResultItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public float Score { get; set; }
    }
}