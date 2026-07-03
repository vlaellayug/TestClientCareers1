namespace Ph.Dashboards.Models
{
    public sealed class OpenAIBlogRequest : OpenAIRequestBase
    {
        public string Topic { get; set; } = string.Empty;
    }
}
