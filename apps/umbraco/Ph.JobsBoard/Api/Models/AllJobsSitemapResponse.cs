namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response for GET /jobs/sitemap: every job in the index with only the fields a sitemap needs
    /// (id and URLs). Not a general-purpose jobs listing; use /jobs/search for that.
    /// </summary>
    public sealed class AllJobsSitemapResponse
    {
        public int TotalCount { get; set; }
        public List<AllJobsSitemapItem> Jobs { get; set; } = [];
    }
}
