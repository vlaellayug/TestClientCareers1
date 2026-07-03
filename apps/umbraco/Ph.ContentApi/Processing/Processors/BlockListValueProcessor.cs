using System.Reflection;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Services;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes Umbraco BlockListModel objects by serializing each block item through the block serialization service.
    /// This processor handles the complex structure of block lists, ensuring that each block's content and settings
    /// are properly serialized while maintaining the hierarchical structure expected by front-end applications.
    /// </summary>
    public class BlockListValueProcessor : BaseValueProcessor
    {
        private readonly IBlockSerializationService blockSerializationService;

        /// <summary>
        /// Initializes a new instance with the required block serialization service.
        /// </summary>
        /// <param name="blockSerializationService">Service for serializing individual block items</param>
        public BlockListValueProcessor(IBlockSerializationService blockSerializationService)
        {
            this.blockSerializationService = blockSerializationService;
        }

        /// <summary>
        /// Determines if this processor can handle BlockListModel types.
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type is BlockListModel</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            return typeof(BlockListModel).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Override ProcessAsync to bypass automatic collection handling since BlockListModel
        /// should be processed as a single unit through the block serialization service.
        /// </summary>
        /// <param name="value">The value to process</param>
        /// <param name="context">The processing context for nested value handling</param>
        /// <param name="propertyInfo">Optional property information</param>
        /// <returns>The processed value ready for serialization</returns>
        public override Task<object?> ProcessAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo = null)
        {
            // Directly call ProcessSingleValueAsync - bypass collection logic entirely
            return ProcessSingleValueAsync(value, context, propertyInfo);
        }

        /// <summary>
        /// Asynchronously processes a single BlockListModel by serializing each block item and wrapping them in an items collection.
        /// Each block is processed through the block serialization service to ensure proper content and settings handling.
        /// </summary>
        /// <param name="value">The BlockListModel to process</param>
        /// <param name="context">The processing context for nested value handling</param>
        /// <param name="propertyInfo">Optional property information (not used in this processor)</param>
        /// <returns>An object with an 'items' property containing the serialized blocks</returns>
        protected override async Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is not BlockListModel blockList)
                return null;

            var items = new List<ApiBlockItem>();
            foreach (var block in blockList)
            {
                var serializedBlock = await this.blockSerializationService.SerializeBlockItemAsync(block, context);
                items.Add(serializedBlock);
            }

            return new ApiBlockListModel
            {
                Items = items
            };
        }
    }
}
