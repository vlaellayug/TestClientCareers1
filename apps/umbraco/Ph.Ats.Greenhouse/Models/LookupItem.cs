using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// An individual item in a lookup response.
    /// </summary>
    public class LookupItem
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        public override string ToString() => $"{Id}: {Text}";
    }

    /// <summary>
    /// Lookup metadata for paging
    /// </summary>
    public class LookupMeta
    {
        [JsonPropertyName("total_count")]
        public int TotalCount { get; set; }

        [JsonPropertyName("per_page")]
        public int PerPage { get; set; }


        public override string ToString() => $"Total: {TotalCount}";
    }

    /// <summary>
    /// Lookup response from Greenhouse API.
    /// </summary>
    public class LookupResponse
    {
        [JsonPropertyName("items")]
        public List<LookupItem> Items { get; set; } = [];

        [JsonPropertyName("meta")]
        public LookupMeta Meta { get; set; } = new LookupMeta();
    }
}
