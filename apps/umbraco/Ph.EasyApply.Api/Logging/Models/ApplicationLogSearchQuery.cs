namespace Ph.EasyApply.Api.Logging.Models
{
    /// <summary>
    /// Used to capture the search criteria for application logs. 
    /// This class is designed to be flexible, allowing for various combinations of search parameters to filter logs effectively. 
    /// It includes properties for status, job identifiers, error details, and a date range, as well as pagination support for efficient retrieval of log entries.
    /// </summary>
    public class ApplicationLogSearchQuery
    {
        public string? Status { get; set; }
        public int? UpstreamStatus { get; set; }
        public string? JobId { get; set; }
        public string? JobRef { get; set; }
        public string? ErrorCode { get; set; }
        public string? SubmissionGroupId { get; set; }
        public string? LangCode { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public int? DaysBack { get; set; }

        public long Page { get; set; } = 1;
        public long ItemsPerPage { get; set; } = 50;
    }
}
