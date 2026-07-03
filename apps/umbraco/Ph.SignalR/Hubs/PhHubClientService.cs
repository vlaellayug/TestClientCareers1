using Microsoft.AspNetCore.SignalR;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// This is the Ph client instance of the SignalR hub
    /// </summary>
    /// <remarks>Most of the work is done in the base class</remarks>
    public sealed class PhHubClientService : HubClientBase<PhHub>, IPhHubClientService
    {
        public PhHubClientService(IHubContext<PhHub> hubContext) : base(hubContext)
        {
        }
    }
}
