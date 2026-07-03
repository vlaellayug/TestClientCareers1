using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Modules.Favicon
{
    /// <summary>
    /// Exposes the site favicon URL to the Umbraco backoffice via server variables.
    /// </summary>
    /// <remarks>
    /// The favicon URL is made available to the Angular backoffice at:
    /// <c>Umbraco.Sys.ServerVariables.phBackofficeFavicon.faviconUrl</c>
    /// This is used by ph.favicon.js to dynamically replace the backoffice favicon.
    /// </remarks>
    public sealed class FaviconServerVariablesHandler : INotificationHandler<ServerVariablesParsingNotification>
    {
        private readonly IFaviconService faviconService;

        public FaviconServerVariablesHandler(IFaviconService faviconService)
        {
            this.faviconService = faviconService;
        }

        /// <summary>
        /// Adds the favicon URL to the server variables collection when the backoffice loads.
        /// </summary>
        public void Handle(ServerVariablesParsingNotification notification)
        {
            notification.ServerVariables.Add("phBackofficeFavicon", new
            {
                faviconUrl = faviconService.GetFaviconUrl()
            });
        }
    }
}
