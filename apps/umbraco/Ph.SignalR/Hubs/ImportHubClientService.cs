using Microsoft.AspNetCore.SignalR;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// This is the job import client instance of the SignalR hub
    /// </summary>
    /// <remarks>Most of the work is done in the base class</remarks>
    public sealed class ImportHubClientService : HubClientBase<ImportHub>, IImportHubClientService
    {
        public ImportHubClientService(IHubContext<ImportHub> hubContext) : base(hubContext)
        {
        }
    }
}
