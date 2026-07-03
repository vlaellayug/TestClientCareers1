using Microsoft.Extensions.Options;
using Ph.Geocoding.HttpRest;
using Ph.Geocoding.Models;
using Ph.Rest;

namespace Ph.Geocoding.Services
{
    /// <summary>
    /// Geocoding REST service using the Google Geocoding API v4
    /// </summary>
    /// <remarks>
    /// See https://developers.google.com/maps/documentation/geocoding/geocoding
    /// </remarks>
    public sealed class GeocodingRestService
    {
        private const string ApiKeyHeader = "X-Goog-Api-Key";

        private readonly GoogleRestClient restClient;
        private readonly IOptions<GoogleApiConfig> config;

        public GeocodingRestService(GoogleRestClient restClient, IOptions<GoogleApiConfig> config)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config;
        }

        /// <summary>
        /// Geocodes an address using the Google Geocoding API v4
        /// </summary>
        /// <param name="address">The unstructured address to geocode</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A response</returns>
        public async Task<ResponseWrapper<GeocodingResponse>> GeocodeAddress(string address, CancellationToken cancellationToken = default)
        {
            // In v4 the address is a path segment and the API key is supplied via a request header.
            EnsureApiKeyHeader();

            var response = await this.restClient.Get<GeocodingResponse>("v4/geocode/address", includeJson: false, cancellationToken, address);

            return response;
        }

        /// <summary>
        /// Adds (or refreshes) the API key header on the shared HTTP client.
        /// </summary>
        private void EnsureApiKeyHeader()
        {
            var headers = this.restClient.Client.DefaultRequestHeaders;

            if (headers.TryGetValues(ApiKeyHeader, out _))
            {
                headers.Remove(ApiKeyHeader);
            }

            headers.Add(ApiKeyHeader, config.Value.GeocodingApiKey);
        }
    }
}
