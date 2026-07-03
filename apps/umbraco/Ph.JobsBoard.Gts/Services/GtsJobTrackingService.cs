using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Gts.Api;
using Ph.Gts.Api.Services;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Used to log GTS tracking events
    /// </summary>
    public sealed class GtsJobTrackingService : IJobTrackingService
    {
        private readonly ISessionManager sessionManager;
        private readonly GtsEventService gtsEventService;
        private readonly ILogger<GtsJobTrackingService> logger;
        private readonly GtsIdMapperService gtsIdMapperService;
        private string? _requestId;

        public GtsJobTrackingService(ISessionManager sessionManager, GtsEventService gtsEventService, ILogger<GtsJobTrackingService> logger, GtsIdMapperService gtsIdMapperService)
        {
            this.sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
            this.gtsEventService = gtsEventService ?? throw new ArgumentNullException(nameof(gtsEventService));
            this.logger = logger;
            this.gtsIdMapperService = gtsIdMapperService;
        }

        /// <summary>
        /// Registers a job detail view
        /// </summary>
        public async Task TrackJobView(string name, CancellationToken cancellationToken = default)
        {
            await TrackJobEvent(name, JobEvent.Types.JobEventType.View, cancellationToken);
        }

        /// <summary>
        /// Registes a job favourite (save) view
        /// </summary>
        public async Task TrackJobFavourite(string id, CancellationToken cancellationToken = default)
        {
            if (gtsIdMapperService.TryGetJobNameFromReference(id, out var jobName))
            {
                await TrackJobEvent(jobName.ToString(), JobEvent.Types.JobEventType.Bookmark, cancellationToken);
            }
        }

        /// <summary>
        /// Registers when a candidate clicks apply button
        /// </summary>
        public async Task TrackJobApplyRedirect(string id, CancellationToken cancellationToken = default)
        {
            if (gtsIdMapperService.TryGetJobNameFromReference(id, out var jobName))
            {
                await TrackJobEvent(jobName.ToString(), JobEvent.Types.JobEventType.ApplicationRedirect, cancellationToken);
            }
        }

        /// <summary>
        /// Retrieves the last RequestId from session. This should have been stored by the <see cref="GtsJobSearchService"/> after the search has been made.
        /// </summary>
        /// <returns>The Request ID or null if not found</returns>
        private async Task<string?> GetRequestIdFromSession()
        {
            if (_requestId == null && sessionManager.HasSession)
            {
                _requestId = await sessionManager.Session.GetStringAsync(GtsConfig.RequestIdSessionKey);
            }

            return _requestId;
        }

        /// <summary>
        /// Tracks a GTS job event
        /// </summary>
        /// <param name="name">The job name (the full path)</param>
        /// <param name="eventType">The type of event to track</param>
        /// <remarks>We don't await this so we don't need to wait for a response</remarks>
        private async Task TrackJobEvent(string name, JobEvent.Types.JobEventType eventType, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();

            var requestId = await GetRequestIdFromSession();

            if (!string.IsNullOrEmpty(requestId))
            {
                try
                {
                   var _ = gtsEventService.SendGtsJobClientEventAsync(requestId, name, eventType, cancellationToken: cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "GTS: Error sending {eventType} for job {id} for request {requestId}", eventType, name, requestId);
                }
            }
        }
    }
}
