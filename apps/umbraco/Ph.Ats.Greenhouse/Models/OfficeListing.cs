using System.Text.Json.Serialization;

namespace Ph.Ats.Greenhouse.Models
{
    /// <summary>
    /// Represents a model that stores the listing of office data
    /// </summary>
    public class OfficeListing
    {
        [JsonPropertyName("offices")]
        public IEnumerable<Office> Offices { get; set; } = [];

        public bool HasOffices => Offices != null && Offices.Any();
    }
}