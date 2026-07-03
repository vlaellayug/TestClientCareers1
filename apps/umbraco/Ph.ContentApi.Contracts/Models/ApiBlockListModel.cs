using Ph.ContentApi.Contracts.Attributes;

namespace Ph.ContentApi.Contracts.Models
{
    [SwaggerSchema]
    public class ApiBlockListModel
    {
        public IEnumerable<ApiBlockItem>? Items { get; set; }
    }
}
