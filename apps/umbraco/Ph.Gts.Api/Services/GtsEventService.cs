using Google.Cloud.Talent.V4;
using Google.Protobuf.WellKnownTypes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// For sending client events to GTS so Google can track everything, like they enjoy
    /// </summary>
    public sealed class GtsEventService
    {
        private readonly IOptions<GtsConfig> gtsConfig;
        private readonly GtsClientBuilderService clientBuilderService;
        private readonly ILogger<GtsEventService> logger;

        public GtsEventService(IOptions<GtsConfig> gtsConfig, GtsClientBuilderService clientBuilderService, ILogger<GtsEventService> logger)
        {
            this.gtsConfig = gtsConfig;
            this.clientBuilderService = clientBuilderService;
            this.logger = logger;
        }

        /// <summary>
        /// Sends a GTS client event for a single job
        /// </summary>
        /// <param name="requestId">The ID of the request that preceded this event (typically a search)</param>
        /// <param name="jobIdentifier">The full name of the job (not the reference!)</param>
        /// <param name="jobEventType">The type of event to register</param>
        /// <param name="notes">Any optional notes to send</param>
        /// <returns>The result</returns>
        public async Task<ClientEvent> SendGtsJobClientEventAsync(string requestId, string jobIdentifier, JobEvent.Types.JobEventType jobEventType, string? notes = null, CancellationToken cancellationToken = default)
        {
            return await SendGtsJobsClientEventAsync(requestId, jobIdentifier.AsEnumerableOfOne(), jobEventType, notes, cancellationToken);
        }

        /// <summary>
        /// Sends a GTS client event for multiple jobs
        /// </summary>
        /// <param name="requestId">The ID of the request that preceded this event (typically a search)</param>
        /// <param name="jobIdentifiers">The list of job names to send the event for (not the references!)</param>
        /// <param name="jobEventType">The type of event to register</param>
        /// <param name="notes">Any optional notes to send</param>
        /// <returns>The result</returns>
        public async Task<ClientEvent> SendGtsJobsClientEventAsync(string requestId, IEnumerable<string> jobIdentifiers, JobEvent.Types.JobEventType jobEventType, string? notes = null, CancellationToken cancellationToken = default)
        {
            var jobEvent = new JobEvent
            {
                Type = jobEventType
            };

            jobEvent.Jobs.Add(jobIdentifiers);

            var clientEvent = new ClientEvent()
            {
                RequestId = requestId,
                EventId = Guid.NewGuid().ToString(),
                CreateTime = Timestamp.FromDateTime(DateTime.UtcNow),
                JobEvent = jobEvent
            };

            if (!string.IsNullOrEmpty(notes))
            {
                clientEvent.EventNotes = notes;
            }

            var result = await SendGtsClientEventAsync(clientEvent, cancellationToken);

            return result;
        }

        /// <summary>
        /// Sends a "raw" client event that you must specify
        /// </summary>
        /// <param name="clientEvent">The event to send</param>
        /// <returns>The result</returns>
        public async Task<ClientEvent> SendGtsClientEventAsync(ClientEvent clientEvent, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var eventClient = await clientBuilderService.GetEventServiceClientAsync(cancellationToken);

            var result = await eventClient.CreateClientEventAsync(this.gtsConfig.Value.TenantName, clientEvent, cancellationToken);

            logger.LogDebug("GTS client event request {RequestId} ({EventId}) [{jobEventType}] returned {EventCase} {EventNotes} {CreateTime}",
                clientEvent.RequestId, clientEvent.EventId, clientEvent.JobEvent, result.EventCase, result.EventNotes, result.CreateTime);

            return result;
        }
    }
}
