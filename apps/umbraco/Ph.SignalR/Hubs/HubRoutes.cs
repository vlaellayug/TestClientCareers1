using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Hosting;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Routing;

namespace Ph.SignalR.Hubs
{
    /// <summary>
    /// Used for routing signalR hub
    /// </summary>
    public sealed class HubRoutes : IAreaRoutes
    {
        private readonly IRuntimeState runtimeState;
        private readonly string umbracoPathSegment;

        /// <summary>
        ///  Constructor (called via DI)
        /// </summary>
        public HubRoutes(IOptions<GlobalSettings> globalSettings, IHostingEnvironment hostingEnvironment, IRuntimeState runtimeState)
        {
            this.runtimeState = runtimeState;
            this.umbracoPathSegment = globalSettings.Value.GetUmbracoMvcArea(hostingEnvironment);
        }

        /// <summary>
        /// Create the signalR routes for the Hub
        /// </summary>
        public void CreateRoutes(IEndpointRouteBuilder endpoints)
        {
            switch (this.runtimeState.Level)
            {
                case Umbraco.Cms.Core.RuntimeLevel.Run:
                    endpoints.MapHub<ImportHub>(GetHubRoute(nameof(ImportHub)));
                    endpoints.MapHub<PhHub>(GetHubRoute(nameof(PhHub)));
                    break;
            }
        }

        /// <summary>
        /// Get the path to the hub SignalR route
        /// </summary>
        public string GetHubRoute(string name)
        {
            return $"/{this.umbracoPathSegment}/{name}";
        }
    }
}
