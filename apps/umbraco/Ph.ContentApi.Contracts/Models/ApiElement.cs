using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models.DeliveryApi;

namespace Ph.ContentApi.Contracts.Models
{
    public class ApiElement : IApiElement
    {
        public Guid Id { get; set; }

        [JsonPropertyOrder(-100)]
        public string ContentType { get; set; } = string.Empty;

        public required IDictionary<string, object?> Properties { get; set; }
    }
}
