using Ph.BasePackage.Models;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// Represents the generic hub client service
    /// </summary>
    public interface IHubClientService
    {
        Task SendAlertAsync(AlertModel alert, CancellationToken cancellationToken = default);

        Task SendAlertsAsync(IEnumerable<AlertModel> alerts, CancellationToken cancellationToken = default);

        Task SendErrorAlertAsync(string message, Exception? ex = null, CancellationToken cancellationToken = default);

        Task SendImportMessageAsync<TObject>(TObject item, CancellationToken cancellationToken = default);

        Task SendInfoAlertAsync(string message, CancellationToken cancellationToken = default);

        Task SendMessageAsync<TObject>(string name, TObject item, CancellationToken cancellationToken = default);

        Task SendSuccessAlertAsync(string message, CancellationToken cancellationToken = default);

        Task SendWarningAlertAsync(string message, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Represents an import SignalR Hub client
    /// </summary>
    public interface IImportHubClientService : IHubClientService
    {
    }

    /// <summary>
    /// Represents a Ph SignalR Hub client
    /// </summary>
    public interface IPhHubClientService : IHubClientService
    {
    }
}