using Ph.Beamery.Api.Models;
using Ph.Beamery.Api.Models.Json;
using Ph.Rest;

namespace Ph.Beamery.Api.Services
{
    /// <summary>
    /// Low-level service interface for interacting with the Beamery Attract Events API.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This interface provides direct access to Beamery API operations. For higher-level
    /// event retrieval with caching and filtering logic, use <c>IBeameryEventsService</c>
    /// from the <c>Ph.Modules.Events.Beamery</c> namespace instead.
    /// </para>
    /// <para>
    /// All methods return <see cref="ResponseWrapper{T}"/> which includes success/failure
    /// status and error information alongside the response model.
    /// </para>
    /// </remarks>
    /// <seealso href="https://frontier.beamery.com/swagger-ui/">Beamery API Documentation</seealso>
    public interface IBeameryService
    {
        /// <summary>
        /// Searches for events using the Beamery Attract Events search endpoint.
        /// </summary>
        /// <param name="request">The search request containing filters, pagination, and sorting options.</param>
        /// <returns>A paginated list of events matching the search criteria.</returns>
        /// <seealso href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents-search-post">API Reference</seealso>
        Task<ResponseWrapper<AttractEventList>> GetEvents(AttractEventRequest request);

        /// <summary>
        /// Retrieves a single event by its unique Beamery identifier.
        /// </summary>
        /// <param name="id">The Beamery event ID.</param>
        /// <returns>The event details including relations, metrics, and custom fields.</returns>
        /// <seealso href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents--attractEventId--get">API Reference</seealso>
        Task<ResponseWrapper<AttractEvent>> GetEventById(string id);

        /// <summary>
        /// Retrieves all custom field definitions configured for Attract events.
        /// </summary>
        /// <returns>A list of custom fields with their options and metadata.</returns>
        /// <seealso href="https://frontier.beamery.com/swagger-ui/#operation--attractEvents-customfields-get">API Reference</seealso>
        Task<ResponseWrapper<ListAttractEventCustomFields>> GetCustomFields();
    }
}
