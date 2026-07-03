using System.Text.Json.Serialization;

namespace Ph.CultureHq.Models
{
    /// <summary>
    /// The wire response from <c>GET /api/partner/approved-stories</c>.
    /// </summary>
    public sealed class ApprovedStoriesResponse
    {
        [JsonPropertyName("stories")]
        public List<StoryDto> Stories { get; set; } = [];

        [JsonPropertyName("pagination")]
        public PaginationDto Pagination { get; set; } = new();

        [JsonPropertyName("search")]
        public SearchMetadataDto Search { get; set; } = new();
    }
}
