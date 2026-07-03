using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Tracks job events. For Azure Search, this doesn't do anything
    /// </summary>
    /// <remarks>
    /// This is more for GTS, but could be expanded to do stuff here if required
    /// </remarks>
    public sealed class AzureJobTrackingService : IJobTrackingService
    {
        public Task TrackJobApplyRedirect(string identifier, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task TrackJobFavourite(string identifier, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task TrackJobView(string identifier, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
