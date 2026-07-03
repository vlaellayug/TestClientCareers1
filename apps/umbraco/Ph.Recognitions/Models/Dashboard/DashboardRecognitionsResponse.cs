using System.Text.Json.Serialization;

namespace Ph.Recognitions.Models.Dashboard
{
    public class DashboardRecognitionsResponse
    {
        [JsonPropertyName("totalCount")]
        public long TotalCount { get; set; }

        [JsonPropertyName("items")]
        public IEnumerable<DashboardRecognition> Items { get; set; } = Enumerable.Empty<DashboardRecognition>();
    }
}