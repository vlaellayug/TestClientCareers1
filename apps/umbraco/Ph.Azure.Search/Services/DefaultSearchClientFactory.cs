using System.Text.Json;
using Azure;
using Azure.Core.Serialization;
using Azure.Search.Documents;
using Microsoft.Extensions.Options;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Singleton used to create a single instance of the Azure Search Client from configuration
    /// </summary>
    public sealed class DefaultSearchClientFactory : ISearchClientFactory
    {
        public DefaultSearchClientFactory(IOptions<AzureSearchConfig> azureConfigOptions)
        {
            JsonSerializerOptions serializerOptions = new()
            {
                Converters =
                {
                    new MicrosoftSpatialGeoJsonConverter()
                },
                DefaultBufferSize = 1024 * 24 // stops exceptions for large job bodies
            };

            SearchClientOptions clientOptions = new()
            {
                Serializer = new JsonObjectSerializer(serializerOptions)
            };

            clientOptions.Retry.NetworkTimeout = TimeSpan.FromSeconds(3);

            // If the server is down, 1 retry is usually enough to rule out a blip.
            clientOptions.Retry.MaxRetries = 1;

            // Set a shorter delay between retries
            clientOptions.Retry.Delay = TimeSpan.FromMilliseconds(500);

            var config = azureConfigOptions.Value ?? throw new ArgumentNullException(nameof(azureConfigOptions));
            this.SearchClient = new SearchClient(config.SearchServiceEndPoint, config.IndexName, new AzureKeyCredential(config.QueryApiKey), clientOptions);
        }

        /// <summary>
        /// Gets the configured search client
        /// </summary>
        public SearchClient SearchClient { get; private set; }
    }
}
