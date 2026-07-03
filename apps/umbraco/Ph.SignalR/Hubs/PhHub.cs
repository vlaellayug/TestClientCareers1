using Microsoft.AspNetCore.SignalR;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// The SignalR hub
    /// </summary>
    public sealed class PhHub : Hub<ISignalHub>
    {
        public string GetConnectionId() => Context.ConnectionId;
    }
}

