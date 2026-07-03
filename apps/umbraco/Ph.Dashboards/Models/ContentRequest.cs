namespace Ph.Dashboards.Models
{
    public sealed class ContentRequest : OpenAIRequestBase
    {
        public string Name { get; set; } = string.Empty;

        public string? Culture { get; set; }

        public int ParentId { get; set; }
    }
}
