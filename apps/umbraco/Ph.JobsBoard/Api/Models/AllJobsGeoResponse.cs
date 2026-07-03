namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Response for GET /jobs/geo — every job in the index with geo/map-optimised slim fields only.
    /// Not intended as a general-purpose jobs listing; use /jobs/search for that.
    /// </summary>
    public sealed class AllJobsGeoResponse
    {
        public int TotalCount { get; set; }
        public List<AllJobsGeoItem> Jobs { get; set; } = [];
    }
}
