using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores the job display dates
    /// </summary>
    public class JobDate
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("first_published_at")]
        public DateTime DisplayDate { get; set; }

        [JsonPropertyName("external")]
        public bool IsExternalJob { get; set; }

        public override string ToString() => DisplayDate.ToString();
    }
}