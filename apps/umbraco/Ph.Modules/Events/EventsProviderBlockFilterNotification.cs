using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Modules.Events.Configuration;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Events
{
    /// <summary>
    /// Notification handler that filters out configured blocks from block list pickers
    /// based on the active events provider.
    /// </summary>
    /// <remarks>
    /// This works by intercepting the SendingContentNotification and modifying the block list
    /// property configuration to remove block types from inactive providers.
    /// The content type keys are resolved from aliases and cached using Umbraco's AppPolicyCache.
    /// </remarks>
    public class EventsProviderBlockFilterNotification : INotificationHandler<SendingContentNotification>
    {
        private const string BlockListEditorAlias = "Umbraco.BlockList";
        private const string CacheKey = "EventsProviderBlockFilter_HiddenBlockKeys";

        private readonly IOptions<EventsConfig> eventsConfig;
        private readonly IContentTypeService contentTypeService;
        private readonly IAppPolicyCache runtimeCache;
        private readonly IHostEnvironment hostEnvironment;
        private readonly ILogger<EventsProviderBlockFilterNotification> logger;

        public EventsProviderBlockFilterNotification(
            IOptions<EventsConfig> eventsConfig,
            IContentTypeService contentTypeService,
            AppCaches appCaches,
            IHostEnvironment hostEnvironment,
            ILogger<EventsProviderBlockFilterNotification> logger)
        {
            this.eventsConfig = eventsConfig;
            this.contentTypeService = contentTypeService;
            this.runtimeCache = appCaches.RuntimeCache;
            this.hostEnvironment = hostEnvironment;
            this.logger = logger;
        }

        /// <summary>
        /// Handles the notification by filtering blocks from inactive providers.
        /// </summary>
        /// <param name="notification">The content notification being sent to the backoffice</param>
        public void Handle(SendingContentNotification notification)
        {
            // In development mode (non-production environments), show all provider blocks
            if (this.eventsConfig.Value.DevelopmentMode && !this.hostEnvironment.IsProduction())
            {
                return;
            }

            // Get all block aliases from inactive providers
            var inactiveBlockAliases = this.eventsConfig.Value
                .GetInactiveProviderConfigs()
                .SelectMany(c => c.BlockAliases)
                .Distinct()
                .ToArray();

            if (inactiveBlockAliases.Length == 0)
            {
                return;
            }

            // Get cached hidden block keys, or resolve from aliases
            var hiddenKeysSet = GetHiddenBlockKeys(inactiveBlockAliases);
            if (hiddenKeysSet.Count == 0)
            {
                return;
            }

            foreach (var variant in notification.Content.Variants)
            {
                foreach (var tab in variant.Tabs)
                {
                    if (tab.Properties == null)
                    {
                        continue;
                    }

                    foreach (var property in tab.Properties)
                    {
                        FilterBlockListProperty(property, hiddenKeysSet, this.logger);
                    }
                }
            }
        }

        /// <summary>
        /// Gets the hidden block keys from cache, or resolves them from aliases and caches the result.
        /// </summary>
        private HashSet<Guid> GetHiddenBlockKeys(string[] aliases)
        {
            return this.runtimeCache.GetCacheItem(CacheKey, () =>
            {
                var keys = new HashSet<Guid>();

                foreach (var alias in aliases)
                {
                    var contentType = this.contentTypeService.Get(alias);
                    if (contentType != null)
                    {
                        keys.Add(contentType.Key);
                        this.logger.LogDebug("EventsProviderBlockFilter: Resolved alias '{Alias}' to key {Key}", alias, contentType.Key);
                    }
                    else
                    {
                        this.logger.LogWarning("EventsProviderBlockFilter: Could not find content type with alias '{Alias}'", alias);
                    }
                }

                return keys;
            }) ?? [];
        }

        /// <summary>
        /// Filters out configured blocks from a block list property's configuration.
        /// </summary>
        /// <param name="property">The property to filter</param>
        /// <param name="hiddenBlockKeys">Set of block content type keys to hide</param>
        /// <param name="logger">Logger for debugging</param>
        private static void FilterBlockListProperty(ContentPropertyDisplay property, HashSet<Guid> hiddenBlockKeys, ILogger logger)
        {
            // Check if this is a block list property
            var config = property.ConfigNullable;
            if (property.Editor != BlockListEditorAlias || config == null)
            {
                return;
            }

            // The config contains a "blocks" array with the available block configurations
            if (!config.TryGetValue("blocks", out var blocksObj))
            {
                return;
            }

            // Handle different possible types for the blocks array
            IList<object>? blocksList = blocksObj switch
            {
                IList<object> list => list,
                System.Collections.IEnumerable enumerable => enumerable.Cast<object>().ToList(),
                _ => null
            };

            if (blocksList == null)
            {
                return;
            }

            var originalCount = blocksList.Count;

            // Filter out blocks where contentElementTypeKey is in the hidden keys set
            var filteredBlocks = blocksList
                .Where(block =>
                {
                    var key = ExtractContentElementTypeKey(block);
                    return !key.HasValue || !hiddenBlockKeys.Contains(key.Value);
                })
                .ToList();

            if (filteredBlocks.Count < originalCount)
            {
                logger.LogDebug("EventsProviderBlockFilter: Filtered blocks from property '{Alias}' ({Original} -> {Filtered} blocks)",
                    property.Alias, originalCount, filteredBlocks.Count);
                config["blocks"] = filteredBlocks;
            }
        }

        /// <summary>
        /// Extracts the contentElementTypeKey from a block configuration object.
        /// </summary>
        private static Guid? ExtractContentElementTypeKey(object block)
        {
            object? keyValue = null;

            // Try different ways to extract the contentElementTypeKey
            if (block is IDictionary<string, object> dictObj)
            {
                dictObj.TryGetValue("contentElementTypeKey", out keyValue);
            }
            else if (block is IDictionary<string, object?> dictNullable)
            {
                dictNullable.TryGetValue("contentElementTypeKey", out keyValue);
            }
            else
            {
                // Try reflection as last resort
                var keyProperty = block.GetType().GetProperty("ContentElementTypeKey")
                    ?? block.GetType().GetProperty("contentElementTypeKey");
                if (keyProperty != null)
                {
                    keyValue = keyProperty.GetValue(block);
                }
            }

            if (keyValue is Guid guid)
            {
                return guid;
            }

            if (keyValue != null && Guid.TryParse(keyValue.ToString(), out var parsedGuid))
            {
                return parsedGuid;
            }

            return null;
        }
    }
}
