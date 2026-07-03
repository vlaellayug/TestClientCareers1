using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Trees;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Dashboards.Media
{
    public sealed class MediaNotificationHandler : INotificationHandler<MenuRenderingNotification>
    {
        private readonly IOptions<FeaturesConfig> config;

        public MediaNotificationHandler(IOptions<FeaturesConfig> config)
        {
            this.config = config;
        }

        /// <summary>
        /// Adds the alt text image classifier to the Media menu
        /// </summary>
        /// <param name="notification">The notification details</param>
        public void Handle(MenuRenderingNotification notification)
        {
            if (config.Value.MediaClassifier && notification.TreeAlias.Equals(Constants.Trees.Media) && notification.NodeId == "-1")
            {
                var menuItem = new MenuItem("phMediaClassifier", "Add Alt Text");
                menuItem.LaunchDialogView("/App_Plugins/Ph.Media/Classify.html", "Add Alt Text to Media");
                menuItem.Icon = "wand";

                if (notification.Menu.Items.Count > 4)
                {
                    notification.Menu.Items.Insert(4, menuItem);
                }
                else
                {
                    notification.Menu.Items.Add(menuItem);
                }
            }
        }
    }
}
