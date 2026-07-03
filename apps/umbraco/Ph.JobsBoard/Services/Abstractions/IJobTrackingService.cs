namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Represents a service for tracking job events (usually for GTS)
    /// </summary>
    public interface IJobTrackingService
    {
        Task TrackJobApplyRedirect(string name, CancellationToken cancellationToken = default);

        Task TrackJobFavourite(string name, CancellationToken cancellationToken = default);

        Task TrackJobView(string name, CancellationToken cancellationToken = default);
    }
}