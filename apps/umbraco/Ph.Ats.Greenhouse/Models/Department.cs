using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores department data
    /// </summary>
    public class Department
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("child_ids")]
        public IEnumerable<long> ChildIds { get; set; } = [];

        [JsonPropertyName("parent_id")]
        public long? ParentId { get; set; }

        public override string ToString() => $"Name: {Name}, Id: {Id}, Parent Id: {ParentId}, Child Ids: {string.Join(" | ", ChildIds)}";
    }
}
