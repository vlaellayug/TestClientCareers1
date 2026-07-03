namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Represents a resonse from the Bulk Content update request
    /// </summary>
    public sealed class BulkContentResponse
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
