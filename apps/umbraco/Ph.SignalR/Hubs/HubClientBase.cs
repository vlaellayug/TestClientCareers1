using Microsoft.AspNetCore.SignalR;
using Ph.BasePackage.Models;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// Base signalR Hub with standard methods
    /// </summary>
    /// <typeparam name="T">The hub to use</typeparam>
    public abstract class HubClientBase<T> : IHubClientService where T : Hub
    {
        private readonly IHubContext<T> hubContext;

        public HubClientBase(IHubContext<T> hubContext)
        {
            this.hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        }

        /// <summary>
        /// Send an <paramref name="item"/> to the client with the message name of <paramref name="name"/>
        /// </summary>
        /// <param name="name">The name of the message, referenced in the client-side code</param>
        /// <param name="item">An object serialised to JSON that is sent as the message</param>
        public void SendMessage<TObject>(string name, TObject item)
        {
            hubContext.Clients.All.SendAsync(name, item).Wait();
        }

        /// <summary>
        /// Send an <paramref name="item"/> to the client with the message name of <paramref name="name"/>
        /// </summary>
        /// <param name="name">The name of the message, referenced in the client-side code</param>
        /// <param name="item">An object serialised to JSON that is sent as the message</param>
        public async Task SendMessageAsync<TObject>(string name, TObject item, CancellationToken cancellationToken = default)
        {
            await hubContext.Clients.All.SendAsync(name, item, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Sends a generic message to client
        /// </summary>
        /// <typeparam name="TObject">The object to send</typeparam>
        /// <param name="item">The item to send</param>
        /// <remarks>
        /// Listen on client side for 'sendImportMessage'
        /// </remarks>
        public virtual void SendImportMessage<TObject>(TObject item) => SendMessage("sendImportMessage", item);

        /// <summary>
        /// Sends a generic message to client
        /// </summary>
        /// <typeparam name="TObject">The object to send</typeparam>
        /// <param name="item">The item to send</param>
        /// <remarks>
        /// Listen on client side for 'sendImportMessage'
        /// </remarks>
        public virtual async Task SendImportMessageAsync<TObject>(TObject item, CancellationToken cancellationToken = default) => await SendMessageAsync("sendImportMessage", item, cancellationToken);

        /// <summary>
        /// Sends an alert message to client
        /// </summary>
        /// <param name="alert">The alert model to send</param>
        /// <remarks>
        /// Listen on client side for 'addAlert'
        /// </remarks>
        public virtual void SendAlert(AlertModel alert) => SendMessage("addAlert", alert);

        /// <summary>
        /// Sends an alert message to client
        /// </summary>
        /// <param name="alert">The alert model to send</param>
        /// <remarks>
        /// Listen on client side for 'addAlert'
        /// </remarks>
        public async virtual Task SendAlertAsync(AlertModel alert, CancellationToken cancellationToken = default) => await SendMessageAsync("addAlert", alert, cancellationToken);

        /// <summary>
        /// Sends a collection of alert messages to the client
        /// </summary>
        /// <param name="alerts">The alerts to send</param>
        public async virtual Task SendAlertsAsync(IEnumerable<AlertModel> alerts, CancellationToken cancellationToken = default)
        {
            foreach (var alert in alerts) 
            { 
                await SendAlertAsync(alert, cancellationToken);
            }
        }

        /// <summary>
        /// Sends an info alert message to the client
        /// </summary>
        /// <param name="message">The information message to send</param>
        public virtual void SendInfoAlert(string message) => SendAlert(new AlertModel(AlertType.Info, message));

        /// <summary>
        /// Sends an info alert message to the client
        /// </summary>
        /// <param name="message">The information message to send</param>
        public async virtual Task SendInfoAlertAsync(string message, CancellationToken cancellationToken = default) => await SendAlertAsync(new AlertModel(AlertType.Info, message), cancellationToken);

        /// <summary>
        /// Sends an error alert message to the client
        /// </summary>
        /// <param name="message">The error message to send</param>
        /// <param name="ex">The optional exception that caused the error</param>
        public virtual void SendErrorAlert(string message, Exception? ex = null) => SendAlert(new AlertModel(AlertType.Danger, message, exception: ex));

        /// <summary>
        /// Sends an error alert message to the client
        /// </summary>
        /// <param name="message">The error message to send</param>
        /// <param name="ex">The optional exception that caused the error</param>
        public async virtual Task SendErrorAlertAsync(string message, Exception? ex = null, CancellationToken cancellationToken = default) => await SendAlertAsync(new AlertModel(AlertType.Danger, message, exception: ex), cancellationToken);

        /// <summary>
        /// Sends an warning alert message to the client
        /// </summary>
        /// <param name="message">The warning message to send</param>
        public virtual void SendWarningAlert(string message) => SendAlert(new AlertModel(AlertType.Warning, message));

        /// <summary>
        /// Sends an warning alert message to the client
        /// </summary>
        /// <param name="message">The warning message to send</param>
        public async virtual Task SendWarningAlertAsync(string message, CancellationToken cancellationToken = default) => await SendAlertAsync(new AlertModel(AlertType.Warning, message), cancellationToken);

        /// <summary>
        /// Sends a success alert message to the client
        /// </summary>
        /// <param name="message">The success message to send</param>
        public virtual void SendSuccessAlert(string message) => SendAlert(new AlertModel(AlertType.Success, message));

        /// <summary>
        /// Sends a success alert message to the client
        /// </summary>
        /// <param name="message">The success message to send</param>
        public async virtual Task SendSuccessAlertAsync(string message, CancellationToken cancellationToken = default) => await SendAlertAsync(new AlertModel(AlertType.Success, message), cancellationToken);
    }
}
