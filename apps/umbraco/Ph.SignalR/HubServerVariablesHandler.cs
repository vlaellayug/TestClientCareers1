using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.SignalR
{
    /// <summary>
    /// Adds hub-related variables that are accessible in Angular
    /// </summary>
    /// <remarks>
    /// See https://24days.in/umbraco-cms/2021/umbraco-9-server-variables/
    /// </remarks>
    public sealed class HubServerVariablesHandler : INotificationHandler<ServerVariablesParsingNotification>
    {
        private readonly HubRoutes hubRoutes;

        public HubServerVariablesHandler(HubRoutes hubRoutes)
        {
            this.hubRoutes = hubRoutes;
        }

        public void Handle(ServerVariablesParsingNotification notification)
        {
            notification.ServerVariables.Add("PhCreativeHubs", new Dictionary<string, object>
            {
                { "importHub",  hubRoutes.GetHubRoute(nameof(ImportHub)) },
                { "phHub",  hubRoutes.GetHubRoute(nameof(PhHub)) }
            });
        }
    }
}
