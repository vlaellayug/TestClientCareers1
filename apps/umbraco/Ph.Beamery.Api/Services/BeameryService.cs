using Microsoft.Extensions.Logging;
using Ph.Beamery.Api.HttpRest;
using Ph.Beamery.Api.Models;
using Ph.Beamery.Api.Models.Json;
using Ph.Rest;

namespace Ph.Beamery.Api.Services
{
    /// <summary>
    /// Implementation of <see cref="IBeameryService"/> that communicates with the Beamery Attract Events API.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This service provides low-level HTTP communication with Beamery's REST API via
    /// <see cref="BeameryRestClient"/>. Authentication is handled automatically through
    /// <see cref="HttpRest.BeameryTokenService"/>.
    /// </para>
    /// <para>
    /// For most use cases, prefer <c>BeameryEventsService</c> which adds caching,
    /// filtering logic, and lookup management on top of this service.
    /// </para>
    /// </remarks>
    public class BeameryService : IBeameryService
    {
        private readonly BeameryRestClient restClient;

        /// <summary>
        /// Initializes a new instance of the <see cref="BeameryService"/> class.
        /// </summary>
        /// <param name="restClient">The HTTP client for Beamery API requests.</param>
        /// <param name="logger">Logger instance (currently unused but available for future diagnostics).</param>
        public BeameryService(BeameryRestClient restClient, ILogger<BeameryRestClient> logger)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
        }

        /// <inheritdoc />
        /// <remarks>
        /// Sends a POST request to <c>/attractEvents/search</c> with the filter criteria.
        /// See <see href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents-search-post">API docs</see>.
        /// </remarks>
        public async Task<ResponseWrapper<AttractEventList>> GetEvents(AttractEventRequest request)
        {
            return await this.restClient.Post<AttractEventList>("attractEvents/search", request);
        }

        /// <inheritdoc />
        /// <remarks>
        /// Sends a GET request to <c>/attractEvents/{id}</c>.
        /// See <see href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents--attractEventId--get">API docs</see>.
        /// </remarks>
        public async Task<ResponseWrapper<AttractEvent>> GetEventById(string id)
        {
            return await this.restClient.Get<AttractEvent>($"attractEvents/{id}");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Sends a GET request to <c>/attractEvents/customfields</c>.
        /// See <see href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents-customfields-get">API docs</see>.
        /// </remarks>
        public async Task<ResponseWrapper<ListAttractEventCustomFields>> GetCustomFields()
        {
            return await this.restClient.Get<ListAttractEventCustomFields>("attractEvents/customfields");
        }
    }
}
