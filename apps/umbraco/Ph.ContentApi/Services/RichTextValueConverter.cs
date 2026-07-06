using Microsoft.Extensions.Logging;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Contracts.Services;
using Ph.ContentApi.Processing;
using Ph.ContentBlocks;
using Ph.Modules.Blocks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Serialization;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Represents a layout item in the rich text editor
    /// </summary>
    internal class RichTextBlockLayoutItem
    {
        public Udi? ContentUdi { get; set; }
        public Udi? SettingsUdi { get; set; }
    }

    /// <summary>
    /// Service for converting Umbraco rich text properties to RichTextValue objects
    /// </summary>
    public class RichTextValueConverter : IRichTextValueConverter
    {
        private const string TinyMceLayoutKey = "Umbraco.TinyMCE";

        private readonly IJsonSerializer jsonSerializer;
        private readonly BlockEditorConverter blockEditorConverter;
        private readonly PropertySerializationPipeline pipeline;
        private readonly IPropertySerializationService propertySerializationService;
        private readonly IBlockFactory blockFactory;
        private readonly ILogger<RichTextValueConverter> logger;

        public RichTextValueConverter(
            IJsonSerializer jsonSerializer,
            BlockEditorConverter blockEditorConverter,
            PropertySerializationPipeline pipeline,
            IPropertySerializationService propertySerializationService,
            IBlockFactory blockFactory,
            ILogger<RichTextValueConverter> logger)
        {
            this.jsonSerializer = jsonSerializer;
            this.blockEditorConverter = blockEditorConverter;
            this.pipeline = pipeline;
            this.propertySerializationService = propertySerializationService;
            this.blockFactory = blockFactory;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<RichTextValue?> ConvertToRichTextValueAsync(IPublishedProperty property, string? culture = null, string? segment = null)
        {
            var richTextEditorValue = ParseRichTextEditorValue(property, culture, segment);
            var markup = richTextEditorValue?.Markup ?? string.Empty;

            if (!HasBlocks(richTextEditorValue))
            {
                return CreateRichTextValue(markup);
            }

            var blocks = await ProcessBlocksAsync(richTextEditorValue!);
            return CreateRichTextValue(markup, blocks);
        }

        /// <summary>
        /// Creates a RichTextValue object with the provided markup and optional blocks
        /// </summary>
        /// <param name="markup">The HTML markup content</param>
        /// <param name="blocks">Optional collection of embedded blocks</param>
        /// <returns>A new RichTextValue instance</returns>
        private static RichTextValue CreateRichTextValue(string markup, IEnumerable<ApiBlockItem>? blocks = null)
        {
            return new RichTextValue
            {
                Markup = markup,
                Blocks = blocks ?? []
            };
        }

        /// <summary>
        /// Parses a published property to extract the rich text editor value with markup and block data
        /// </summary>
        /// <param name="property">The published property to parse</param>
        /// <param name="culture">Optional culture variation</param>
        /// <param name="segment">Optional segment variation</param>
        /// <returns>The parsed RichTextEditorValue or null if parsing fails</returns>
        private RichTextEditorValue? ParseRichTextEditorValue(IPublishedProperty property, string? culture, string? segment)
        {
            try
            {
                // Get the delivery API value which contains the processed markup
                if (property.GetDeliveryApiValue(false, culture, segment) is not Umbraco.Cms.Core.Models.DeliveryApi.RichTextModel deliveryApiValue)
                {
                    return null;
                }

                var markup = deliveryApiValue.Markup ?? string.Empty;

                // If no blocks are present, return simple editor value with markup only
                if (!deliveryApiValue.Blocks.Any())
                {
                    return CreateRichTextEditorValue(markup);
                }

                // Blocks are present, so we need to parse the raw source value to get block data
                var source = property.GetSourceValue(culture, segment);
                if (source == null)
                {
                    return CreateRichTextEditorValue(markup);
                }

                var sourceString = source.ToString();
                if (string.IsNullOrEmpty(sourceString) || !sourceString.DetectIsJson())
                {
                    return CreateRichTextEditorValue(markup);
                }

                // Deserialize the full rich text editor value including blocks
                var rteValue = this.jsonSerializer.Deserialize<RichTextEditorValue>(sourceString);
                if (rteValue != null)
                {
                    // Use the processed markup from delivery API instead of raw source
                    rteValue.Markup = markup;
                }

                return rteValue;
            }
            catch (Exception ex)
            {
                this.logger.LogWarning(ex, "Failed to parse RichTextEditorValue for property '{PropertyAlias}'", property.Alias);
                return null;
            }
        }

        /// <summary>
        /// Creates a simple RichTextEditorValue with markup only and no blocks
        /// </summary>
        /// <param name="markup">The HTML markup content</param>
        /// <returns>A new RichTextEditorValue instance without blocks</returns>
        private static RichTextEditorValue CreateRichTextEditorValue(string markup)
        {
            return new RichTextEditorValue
            {
                Markup = markup,
                Blocks = null
            };
        }

        /// <summary>
        /// Checks if the rich text editor value contains any block content
        /// </summary>
        /// <param name="richTextEditorValue">The editor value to check</param>
        /// <returns>True if blocks are present, false otherwise</returns>
        private static bool HasBlocks(RichTextEditorValue? richTextEditorValue)
        {
            return richTextEditorValue?.Blocks?.ContentData != null
                && richTextEditorValue.Blocks.ContentData.Count != 0;
        }

        /// <summary>
        /// Asynchronously processes block data from the rich text editor value and converts it to API block items
        /// </summary>
        /// <param name="richTextEditorValue">The editor value containing block data</param>
        /// <returns>Collection of API block items ready for serialization</returns>
        private async Task<IEnumerable<ApiBlockItem>> ProcessBlocksAsync(RichTextEditorValue richTextEditorValue)
        {
            // Build a mapping from content UDI to settings UDI using the layout configuration
            var contentToSettingsMap = BuildContentToSettingsMapping(richTextEditorValue);

            // Build a mapping from settings UDI to published element instances
            var settingsElementsMap = BuildSettingsElementsMapping(richTextEditorValue);

            // Convert raw block content data to published elements
            var contentElements = ConvertBlocksToElements(richTextEditorValue);

            // Create API block items by pairing content with their settings
            var blocks = new List<ApiBlockItem>();
            foreach (var element in contentElements)
            {
                var blockItem = await CreateApiBlockItemAsync(element, contentToSettingsMap, settingsElementsMap);
                if (blockItem != null)
                {
                    blocks.Add(blockItem);
                }
            }

            return blocks;
        }

        /// <summary>
        /// Builds a mapping between content block UDIs and their associated settings block UDIs
        /// </summary>
        /// <param name="richTextEditorValue">The editor value containing layout information</param>
        /// <returns>Dictionary mapping content UDIs to settings UDIs</returns>
        private Dictionary<Udi, Udi> BuildContentToSettingsMapping(RichTextEditorValue richTextEditorValue)
        {
            var mapping = new Dictionary<Udi, Udi>();

            if (richTextEditorValue.Blocks?.Layout == null)
            {
                return mapping;
            }

            // Extract the TinyMCE-specific layout configuration
            if (!richTextEditorValue.Blocks.Layout.TryGetValue(TinyMceLayoutKey, out var layoutItemsToken) || layoutItemsToken == null)
            {
                return mapping;
            }

            try
            {
                // Deserialize the layout items which contain the content-to-settings relationships
                var layoutItems = layoutItemsToken.ToObject<List<RichTextBlockLayoutItem>>();
                if (layoutItems == null)
                {
                    return mapping;
                }

                // Build the mapping for items that have both content and settings
                foreach (var item in layoutItems.Where(i => i.ContentUdi != null && i.SettingsUdi != null))
                {
                    mapping[item.ContentUdi!] = item.SettingsUdi!;
                }
            }
            catch (Exception ex)
            {
                this.logger.LogWarning(ex, "Failed to deserialize layout items for rich text blocks");
            }

            return mapping;
        }

        /// <summary>
        /// Builds a mapping between settings block UDIs and their published element instances
        /// </summary>
        /// <param name="richTextEditorValue">The editor value containing settings data</param>
        /// <returns>Dictionary mapping settings UDIs to published elements</returns>
        private Dictionary<Udi, IPublishedElement> BuildSettingsElementsMapping(RichTextEditorValue richTextEditorValue)
        {
            var mapping = new Dictionary<Udi, IPublishedElement>();

            if (richTextEditorValue.Blocks?.SettingsData == null)
            {
                return mapping;
            }

            // Convert each settings data item to a published element and map by UDI
            foreach (var settingsData in richTextEditorValue.Blocks.SettingsData)
            {
                var settingsElement = this.blockEditorConverter.ConvertToElement(settingsData, PropertyCacheLevel.None, false);
                if (settingsElement != null)
                {
                    mapping[settingsElement.GetUdi()] = settingsElement;
                }
            }

            return mapping;
        }

        /// <summary>
        /// Converts raw block content data to published element instances
        /// </summary>
        /// <param name="richTextEditorValue">The editor value containing content data</param>
        /// <returns>Collection of published elements representing block content</returns>
        private IEnumerable<IPublishedElement> ConvertBlocksToElements(RichTextEditorValue richTextEditorValue)
        {
            return richTextEditorValue.Blocks?.ContentData
                .Select(blockData => this.blockEditorConverter.ConvertToElement(blockData, PropertyCacheLevel.None, false))
                .WhereNotNull() ?? [];
        }

        /// <summary>
        /// Asynchronously creates an API block item from a published element and its associated settings
        /// </summary>
        /// <param name="element">The content element</param>
        /// <param name="contentToSettingsMap">Mapping of content UDIs to settings UDIs</param>
        /// <param name="settingsElementsMap">Mapping of settings UDIs to published elements</param>
        /// <returns>An API block item or null if block creation fails</returns>
        private async Task<ApiBlockItem?> CreateApiBlockItemAsync(
            IPublishedElement element,
            Dictionary<Udi, Udi> contentToSettingsMap,
            Dictionary<Udi, IPublishedElement> settingsElementsMap)
        {
            var contentUdi = element.GetUdi();

            // Locate the settings element for this content block
            var (settingsUdi, settingsElement) = GetSettingsElement(contentUdi, contentToSettingsMap, settingsElementsMap);

#pragma warning disable CS8604 // Possible null reference argument
            // Create extended block list item to pass to factory
            var blockListItemExtended = new BlockListItemExtended(contentUdi, element, settingsUdi, settingsElement);
#pragma warning restore CS8604

            // Convert to typed block (may return null if type is not registered)
            var typedBlock = this.blockFactory.CreateTypedBlock(blockListItemExtended);
            if (typedBlock == null)
            {
                return null;
            }

            // Serialize content and optional settings to API elements
            var content = await CreateApiElementAsync(element, typedBlock);
            var settings = settingsElement != null ? await CreateApiElementAsync(settingsElement, settingsElement) : null;

            return new ApiBlockItem(content, settings);
        }

        /// <summary>
        /// Retrieves the settings element associated with a content block
        /// </summary>
        /// <param name="contentUdi">The content block's UDI</param>
        /// <param name="contentToSettingsMap">Mapping of content UDIs to settings UDIs</param>
        /// <param name="settingsElementsMap">Mapping of settings UDIs to published elements</param>
        /// <returns>Tuple containing the settings UDI and element, or nulls if not found</returns>
        private static (Udi? settingsUdi, IPublishedElement? settingsElement) GetSettingsElement(
            Udi contentUdi,
            Dictionary<Udi, Udi> contentToSettingsMap,
            Dictionary<Udi, IPublishedElement> settingsElementsMap)
        {
            // Check if this content block has an associated settings block
            if (!contentToSettingsMap.TryGetValue(contentUdi, out var settingsUdi))
            {
                return (null, null);
            }

            // Retrieve the settings element if it exists
            settingsElementsMap.TryGetValue(settingsUdi, out var settingsElement);
            return (settingsUdi, settingsElement);
        }

        /// <summary>
        /// Asynchronously creates an API element with serialized properties from a published element
        /// </summary>
        /// <param name="element">The published element to serialize</param>
        /// <param name="typedBlock">The typed block representation for property serialization</param>
        /// <returns>An API element ready for JSON serialization</returns>
        private async Task<ApiElement> CreateApiElementAsync(IPublishedElement element, object typedBlock)
        {
            return new ApiElement
            {
                Id = element.Key,
                ContentType = element.ContentType.Alias,
                Properties = await this.propertySerializationService.SerializeTypedBlockPropertiesAsync(typedBlock, this.pipeline)
            };
        }
    }
}
