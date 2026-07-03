using Microsoft.Extensions.DependencyInjection;
using Ph.Modules.Webhooks.Content;
using Ph.Modules.Webhooks.Media;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Webhooks.Events;

namespace Ph.Modules.Webhooks
{
    public class CustomWebhookComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.WebhookEvents().Clear().AddCms(onlyDefault: false);

            builder.WebhookEvents().Add<JobImportedEvent>();

            builder.WebhookEvents().Replace<ContentPublishedWebhookEvent, CustomContentPublishedWebhookEvent>();
            builder.WebhookEvents().Replace<ContentUnpublishedWebhookEvent, CustomContentUnpublishedWebhookEvent>();

            builder.WebhookEvents().Replace<ContentMovedWebhookEvent, CustomContentMovedWebhookEvent>();
            builder.WebhookEvents().Replace<ContentMovedToRecycleBinWebhookEvent, CustomContentMovedToRecycleBinWebhookEvent>();

            builder.WebhookEvents().Replace<MediaSavedWebhookEvent, CustomMediaSavedWebhookEvent>();
            builder.WebhookEvents().Replace<MediaDeletedWebhookEvent, CustomMediaDeletedWebhookEvent>();
            builder.WebhookEvents().Replace<MediaMovedToRecycleBinWebhookEvent, CustomMediaMovedToRecycleBinEvent>();

            builder.Services.AddHostedService<WebhookUrlRewriterService>();
        }
    }
}
