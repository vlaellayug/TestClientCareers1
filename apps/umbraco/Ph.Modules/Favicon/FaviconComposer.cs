using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Modules.Favicon
{
    /// <summary>
    /// Registers the favicon service and server variables handler to expose the site favicon to the backoffice.
    /// </summary>
    public sealed class FaviconComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddSingleton<IFaviconService, FaviconService>();

            builder.AddNotificationHandler<ServerVariablesParsingNotification, FaviconServerVariablesHandler>();
        }
    }
}
