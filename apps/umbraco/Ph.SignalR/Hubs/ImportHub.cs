using Microsoft.AspNetCore.SignalR;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// The SignalR hub. See <see cref="ImportHubClientService"/> for an instance.
    /// </summary>
    public sealed class ImportHub : Hub<ISignalHub>
    {
    }
}
