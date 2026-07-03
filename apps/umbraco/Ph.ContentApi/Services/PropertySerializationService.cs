using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Ph.ContentApi.Caching;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Services;
using Ph.ContentApi.Processing;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Service responsible for serializing properties from various content types into dictionary structures.
    /// </summary>
    public class PropertySerializationService : IPropertySerializationService
    {
        private readonly ILogger<PropertySerializationService> logger;
        private readonly IHttpContextAccessor httpContextAccessor;

        /// <summary>
        /// Initializes a new instance of the PropertySerializationService.
        /// </summary>
        /// <param name="logger">Logger for tracking serialization issues.</param>
        /// <param name="httpContextAccessor">HTTP context accessor for scoped service resolution.</param>
        public PropertySerializationService(ILogger<PropertySerializationService> logger, IHttpContextAccessor httpContextAccessor)
        {
            this.logger = logger;
            this.httpContextAccessor = httpContextAccessor;
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, object?>> SerializePropertiesAsync(IPublishedContent content, IValueProcessorContext context)
        {
            var properties = new Dictionary<string, object?>();
            var contentType = content.GetType();

            // Handle async population for content models that support it
            await TryPopulateContentAsync(content);

            // Use cached reflection to get custom properties
            var contentTypeProperties = PropertyInfoCache.GetContentProperties(contentType);

            foreach (var property in contentTypeProperties)
            {
                try
                {
                    var value = property.GetValue(content);
                    var jsonPropertyName = property.GetCustomAttribute<JsonPropertyNameAttribute>();
                    var propertyName = jsonPropertyName?.Name ?? property.Name.ToCamelCase();

                    if (value != null)
                    {
                        var processedValue = await context.ProcessValueAsync(value, property);
                        if (processedValue != null)
                        {
                            properties[propertyName] = processedValue;
                        }
                    }
                    else
                    {
                        properties[propertyName] = null;
                    }
                }
                catch (Exception ex)
                {
                    this.logger.LogWarning("Failed to serialize property '{PropertyName}' on content type '{ContentType}' (ID: {ContentId}): {ErrorMessage}",
                        property.Name, contentType.Name, content.Id, ex.Message);
                    continue;
                }
            }

            await AddRequestPopulatedPropertiesAsync(content, context, properties);

            return properties;
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, object?>> SerializeTypedBlockPropertiesAsync(object typedBlock, IValueProcessorContext context)
        {
            var properties = new Dictionary<string, object?>();
            var blockType = typedBlock.GetType();

            // Handle async population for blocks that support it (like BlogPostsBlock)
            await TryPopulateBlockAsync(typedBlock);

            // Use cached reflection to get block properties
            var blockProperties = PropertyInfoCache.GetElementProperties(blockType);

            foreach (var property in blockProperties)
            {
                try
                {
                    var value = property.GetValue(typedBlock);
                    if (value != null)
                    {
                        var jsonPropertyName = property.GetCustomAttribute<JsonPropertyNameAttribute>();
                        var propertyName = jsonPropertyName?.Name ?? property.Name.ToCamelCase();

                        properties[propertyName] = await context.ProcessValueAsync(value, property);
                    }
                }
                catch (Exception ex)
                {
                    this.logger.LogWarning("Failed to serialize property '{PropertyName}' on block type '{BlockType}': {ErrorMessage}",
                        property.Name, blockType.Name, ex.Message);
                    continue;
                }
            }

            return properties;
        }

        #region Population Helpers

        /// <summary>
        /// Attempts to asynchronously populate blocks that implement IPopulatableContent.
        /// </summary>
        /// <param name="typedBlock">The typed block to populate.</param>
        private async Task TryPopulateBlockAsync(object typedBlock)
        {
            try
            {
                if (typedBlock is IPopulatableContent populatableContent)
                {
                    var serviceProvider = GetServiceProvider();
                    if (serviceProvider != null)
                    {
                        await populatableContent.PopulateAsync(serviceProvider);
                    }
                }
                else
                {
                    // Fallback: check for PopulateAsync method via reflection for non-interface types
                    var blockType = typedBlock.GetType();
                    var populateMethod = blockType.GetMethod("PopulateAsync", BindingFlags.Public | BindingFlags.Instance);

                    if (populateMethod != null && populateMethod.ReturnType == typeof(Task))
                    {
                        var task = (Task?)populateMethod.Invoke(typedBlock, null);
                        if (task != null)
                        {
                            await task;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                this.logger.LogWarning("Failed to populate block '{BlockType}': {ErrorMessage}",
                    typedBlock.GetType().Name, ex.Message);
            }
        }

        /// <summary>
        /// Attempts to asynchronously populate content models that implement IPopulatableContent.
        /// </summary>
        /// <param name="content">The content model to populate.</param>
        private async Task TryPopulateContentAsync(IPublishedContent content)
        {
            try
            {
                if (content is IPopulatableContent populatableContent)
                {
                    var serviceProvider = GetServiceProvider();
                    if (serviceProvider != null)
                    {
                        await populatableContent.PopulateAsync(serviceProvider);
                    }
                }
            }
            catch (Exception ex)
            {
                this.logger.LogWarning("Failed to populate content '{ContentType}' (ID: {ContentId}): {ErrorMessage}",
                    content.GetType().Name, content.Id, ex.Message);
            }
        }

        /// <summary>
        /// Gets the appropriate service provider for the current context.
        /// Uses HTTP context service provider for scoped services.
        /// </summary>
        /// <returns>Service provider for dependency resolution.</returns>
        private IServiceProvider? GetServiceProvider()
        {
            return this.httpContextAccessor.HttpContext?.RequestServices;
        }

        private async Task AddRequestPopulatedPropertiesAsync(IPublishedContent content, IValueProcessorContext context, Dictionary<string, object?> properties)
        {
            if (content is not SiteSettings)
            {
                return;
            }

            if (GetServiceProvider()?.GetService(typeof(INavigationService)) is INavigationService navigationService)
            {
                properties["navigation"] = await context.ProcessValueAsync(navigationService.GetNavigation());
            }
        }

        #endregion
    }
}
