using System.Text.Json;
using Ph.ContentApi.Configuration;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Interface for serializing Umbraco content to JSON format.
    /// </summary>
    public interface IContentJsonSerializationService
    {
        /// <summary>
        /// Serializes published content to a dictionary structure without properties.
        /// </summary>
        ApiContent SerializeToBasicModel<T>(T content) where T : IPublishedContent;

        /// <summary>
        /// Asynchronously serializes published content to a JSON string.
        /// </summary>
        /// <typeparam name="T">The type of published content.</typeparam>
        /// <param name="content">The content to serialize.</param>
        /// <returns>JSON string representation of the content.</returns>
        Task<string> SerializeToJsonAsync<T>(T content) where T : IPublishedContent;

        /// <summary>
        /// Asynchronously serializes published content to a model structure.
        /// </summary>
        /// <typeparam name="T">The type of published content.</typeparam>
        /// <param name="content">The content to serialize.</param>
        /// <returns>ApiContent model containing content metadata and processed properties.</returns>
        Task<ApiContent> SerializeToModelAsync<T>(T content) where T : IPublishedContent;
    }

    /// <summary>
    /// Main service responsible for converting Umbraco published content into structured JSON format
    /// suitable for delivery via the Content API.
    /// </summary>
    public class ContentJsonSerializationService : IContentJsonSerializationService
    {
        private readonly PropertySerializationPipeline pipeline;
        private readonly IPropertySerializationService propertySerializationService;

        /// <summary>
        /// Initializes a new instance of the ContentJsonSerializationService.
        /// </summary>
        /// <param name="pipeline">The property serialization pipeline for processing values.</param>
        /// <param name="propertySerializationService">Service for serializing content properties.</param>
        public ContentJsonSerializationService(PropertySerializationPipeline pipeline, IPropertySerializationService propertySerializationService)
        {
            this.pipeline = pipeline;
            this.propertySerializationService = propertySerializationService;
        }

        /// <inheritdoc />
        public ApiContent SerializeToBasicModel<T>(T content) where T : IPublishedContent
        {
            return CreateBasicContentModel(content);
        }

        /// <inheritdoc />
        public async Task<string> SerializeToJsonAsync<T>(T content) where T : IPublishedContent
        {
            var model = await SerializeToModelAsync(content);
            return JsonSerializer.Serialize(model, SerializationOptions.JsonOptions);
        }

        /// <inheritdoc />
        public async Task<ApiContent> SerializeToModelAsync<T>(T content) where T : IPublishedContent
        {
            var apiContent = CreateBasicContentModel(content);
            apiContent.Properties = await this.propertySerializationService.SerializePropertiesAsync(content, this.pipeline);
            return apiContent;
        }

        #region Helpers

        /// <summary>
        /// Creates a basic ApiContent model with metadata but without processed properties.
        /// Used by ContentPageProcessor to create ApiContent for routable pages.
        /// </summary>
        internal static ApiContent CreateBasicContentModel(IPublishedContent content)
        {
            return new ApiContent
            {
                ContentType = content.ContentType.Alias,
                Name = content.Name,
                CreateDate = content.CreateDate,
                UpdateDate = content.UpdateDate,
                Id = content.Key,
                Route = RouteInfoHelper.CreateRouteInfo(content),
                Cultures = CreateCultureInfo(content)
            };
        }

        private static Dictionary<string, CultureInfo>? CreateCultureInfo(IPublishedContent content)
        {
            if (!HasCultureVariations(content))
                return null;

            var cultures = BuildCultureInfoDictionary(content);
            return cultures.Count != 0 ? cultures : null;
        }

        private static bool HasCultureVariations(IPublishedContent content)
        {
            return content.ContentType.VariesByCulture();
        }

        private static Dictionary<string, CultureInfo> BuildCultureInfoDictionary(IPublishedContent content)
        {
            var cultures = new Dictionary<string, CultureInfo>();
            var contentCultures = content.Cultures;

            foreach (var culture in contentCultures)
            {
                var cultureCode = culture.Key;
                cultures[cultureCode] = CreateCultureInfoModel(content, cultureCode);
            }

            return cultures;
        }

        private static CultureInfo CreateCultureInfoModel(IPublishedContent content, string cultureCode)
        {
            return new CultureInfo
            {
                Path = content.Url(cultureCode)
            };
        }

        #endregion
    }
}
