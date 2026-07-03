using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks;
using Umbraco.Cms.Core.PublishedCache;

namespace Ph.Modules.Webhooks.Media
{
    [WebhookEvent("Media Moved to Recycle Bin (HD)", Constants.WebhookEvents.Types.Media)]
    public class CustomMediaMovedToRecycleBinEvent : CustomMediaWebhookEventBase<MediaMovedToRecycleBinNotification>
    {
        public CustomMediaMovedToRecycleBinEvent(
            IWebhookFiringService webhookFiringService,
            IWebhookService webhookService,
            IOptionsMonitor<WebhookSettings> webhookSettings,
            IServerRoleAccessor serverRoleAccessor,
            IRelationService relationService,
            IContentService contentService,
            IApiContentRouteBuilder apiContentRouteBuilder,
            IPublishedSnapshotAccessor publishedSnapshotAccessor)
            : base(webhookFiringService, webhookService, webhookSettings, serverRoleAccessor,
                   relationService, contentService, apiContentRouteBuilder, publishedSnapshotAccessor)
        {
        }

        public override string Alias => Constants.WebhookEvents.Aliases.MediaMovedToRecycleBin;

        protected override IEnumerable<IMedia> GetEntitiesFromNotification(MediaMovedToRecycleBinNotification notification)
            => notification.MoveInfoCollection.Select(x => x.Entity);
    }
}
