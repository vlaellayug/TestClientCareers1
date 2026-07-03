using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace Ph.Modules.Events.Umbraco
{
    /// <summary>
    /// A background service that checks for expired events and unpublishes them.
    /// This is registered in the <see cref="Composers.RegisterComposers"/>
    /// It runs every 100 minutes by default but checks if the 'unpublishExpiredEvents' toggle has been set to true on the Event Listing page before running
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/scheduling
    /// </remarks>
    public class EventsManagementBackgroundService : IRecurringBackgroundJob
    {
        private readonly ICoreScopeProvider scopeProvider;
        private readonly IContentService contentService;
        private readonly IContentTypeService contentTypeService;
        private readonly ILogger<EventsManagementBackgroundService> logger;

        public TimeSpan Period { get; set; } = TimeSpan.FromMinutes(100);

        // Runs on all servers
        public ServerRole[] ServerRoles { get => Enum.GetValues<ServerRole>(); }

        /// <summary>
        /// Period doesn't change
        /// </summary>
        public event EventHandler PeriodChanged { add { } remove { } }

        public EventsManagementBackgroundService(ICoreScopeProvider scopeProvider, IContentService contentService, IContentTypeService contentTypeService, ILogger<EventsManagementBackgroundService> logger)
        {
            this.scopeProvider = scopeProvider;
            this.contentService = contentService;
            this.contentTypeService = contentTypeService;
            this.logger = logger;
        }

        /// <summary>
        /// This is called when the background job runs
        /// </summary>
        public Task RunJobAsync()
        {
            using ICoreScope scope = scopeProvider.CreateCoreScope();

            // we first check if it should run based on the "unpublishExpiredEvents" toggle on the Event Listing page

            if (!ShouldThisRun())
            {
                logger.LogInformation("NOT running Events Management background service (checking for expired events) as unpublishExpiredEvents has not been ticked on Event Listing Page...");
                scope.Complete();
                return Task.CompletedTask;
            }

            // get the content type Id for an event
            var eventListingContentTypeId = GetSingleContentTypeIdByAlias("eventListing");

            logger.LogInformation("Running Events Management background service (checking for expired events)...");

            int unpublishedCount = 0;
            int failedCount = 0;
            var today = DateTime.Today;

            // get the content type Id for an event
            var eventContentTypeId = GetSingleContentTypeIdByAlias("event");

            if (eventContentTypeId == null)
            {
                logger.LogWarning("No event content types found so aborting.");
                scope.Complete();
                return Task.CompletedTask;
            }

            // get all content that is an event

            var eventsToCheck = contentService.GetPagedOfType(eventContentTypeId.Value, 0, int.MaxValue, out _, filter: null!).Where(x => x.Published) ?? [];

            // check which have expired and attempt to unpublish them

            foreach (var eventToCheck in eventsToCheck)
            {
                var startDate = eventToCheck.GetValue<DateTime>("startDate");
                var endDate = eventToCheck.GetValue<DateTime?>("endDate");

                if (EventsService.CheckHasExpired(startDate, endDate, today))
                {
                    var result = contentService.Unpublish(eventToCheck);

                    if (result.Success)
                    {
                        unpublishedCount++;
                    }
                    else
                    {
                        logger.LogWarning("Events Management service failed to unpublish event {name} ({id}) : {result}", eventToCheck.Name, eventToCheck.Id, result);
                        failedCount++;
                    }
                }
            }

            logger.LogInformation("Events Management service unpublished {unpublishedCount} events and failed to unpublish {failedCount} events.", unpublishedCount, failedCount);

            // Remember to complete the scope when done.
            scope.Complete();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Checks whether this service should run by checking if the `unpublishExpiredEvents` toggle has been set to true on the Event Listing page
        /// </summary>
        /// <returns>True if it should run; otherwise false</returns>
        private bool ShouldThisRun()
        {
            var eventListingContentTypeId = GetSingleContentTypeIdByAlias("eventListing");

            if (eventListingContentTypeId == null)
            {
                logger.LogInformation("NOT running Events Management background service (checking for expired events) as unpublishExpiredEvents as no Event Listing page found...");
                return false;
            }

            if (eventListingContentTypeId.HasValue)
            {
                var eventsListingPage = contentService.GetPagedOfType(eventListingContentTypeId.Value, 0, int.MaxValue, out _, filter: null!).Where(x => x.Published).FirstOrDefault();
                var unpublish = eventsListingPage?.GetValue<bool>("unpublishExpiredEvents");
                return unpublish ?? false;
            }

            return false;
        }

        /// <summary>
        /// Gets the Id of a content type based on alias
        /// </summary>
        /// <param name="alias">The content alias</param>
        /// <returns>The ID or null if not found</returns>
        private int? GetSingleContentTypeIdByAlias(string alias)
        {
            var types = contentTypeService.GetAllContentTypeIds([alias]);

            if (types == null || !types.Any())
            {
                return null;
            }

            return types.First();
        }
    }
}
