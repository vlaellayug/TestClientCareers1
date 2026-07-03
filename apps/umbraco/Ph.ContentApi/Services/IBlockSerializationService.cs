using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Service for serializing block list items into API models.
    /// </summary>
    public interface IBlockSerializationService
    {
        /// <summary>
        /// Asynchronously serializes a block list item.
        /// </summary>
        /// <param name="block">The block list item to serialize.</param>
        /// <param name="context">The value processing context.</param>
        /// <returns>The serialized block item.</returns>
        Task<ApiBlockItem> SerializeBlockItemAsync(BlockListItem block, IValueProcessorContext context);
    }
}
