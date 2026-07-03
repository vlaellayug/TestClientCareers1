using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Trees;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Dashboards.Translate
{
    public sealed class DictionaryNotificationHandler : INotificationHandler<MenuRenderingNotification>
    {
        /// <summary>
        /// Adds a translate action to the Dictionary menu
        /// </summary>
        /// <param name="notification">The notification details</param>
        public void Handle(MenuRenderingNotification notification)
        {
            if (notification.TreeAlias.Equals(Constants.Trees.Dictionary))
            {
                var menuItem = new MenuItem("phTranslate", "Translate");
                menuItem.LaunchDialogView("/App_Plugins/Ph.Translate/DictTranslate.html", "Translate");
                menuItem.Icon = "shuffle";
                notification.Menu.Items.Add(menuItem);

                var importItem = new MenuItem("phDictionaryImport", "Import CSV");
                importItem.NavigateToRoute("translation/phDictionaryImport/import");
                importItem.Icon = "page-up";
                notification.Menu.Items.Add(importItem);
            }
        }
    }
}
