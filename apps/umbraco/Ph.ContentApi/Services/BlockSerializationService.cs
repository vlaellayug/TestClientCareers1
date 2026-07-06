using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Ph.ContentBlocks;
using Ph.Modules.Blocks;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Service for serializing block list items into API models.
    /// </summary>
    public class BlockSerializationService : IBlockSerializationService
    {
        private readonly IBlockFactory blockFactory;
        private readonly IPropertySerializationService propertySerializationService;

        public BlockSerializationService(
            IBlockFactory blockFactory,
            IPropertySerializationService propertySerializationService)
        {
            this.blockFactory = blockFactory;
            this.propertySerializationService = propertySerializationService;
        }

        /// <inheritdoc />
        public async Task<ApiBlockItem> SerializeBlockItemAsync(BlockListItem block, IValueProcessorContext context)
        {
            // Create extended block item
            var extendedBlock = new BlockListItemExtended(block);

            // Create typed block model based on content type
            var typedBlock = this.blockFactory.CreateTypedBlock(extendedBlock);

            // Serialize the typed block properties
            var blockProperties = typedBlock != null
                ? await this.propertySerializationService.SerializeTypedBlockPropertiesAsync(typedBlock, context)
                : await this.propertySerializationService.SerializeTypedBlockPropertiesAsync(block.Content, context);

            var content = new ApiElement
            {
                ContentType = block.Content.ContentType.Alias,
                Id = block.Content.Key,
                Properties = blockProperties
            };

            ApiElement? settings = null;
            if (block.Settings != null)
            {
                var settingsProperties = await this.propertySerializationService.SerializeTypedBlockPropertiesAsync(block.Settings, context);
                settings = new ApiElement
                {
                    ContentType = block.Settings.ContentType.Alias,
                    Id = block.Settings.Key,
                    Properties = settingsProperties
                };
            }

            return new ApiBlockItem(content, settings);
        }
    }
}
