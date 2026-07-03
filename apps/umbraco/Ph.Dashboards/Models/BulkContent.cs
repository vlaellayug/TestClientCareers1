namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Wrapper for a bulk content response
    /// </summary>
    public sealed class BulkContent
    {
        public List<ContentPage> ContentPages { get; internal set; } = new List<ContentPage>();
    }
}
