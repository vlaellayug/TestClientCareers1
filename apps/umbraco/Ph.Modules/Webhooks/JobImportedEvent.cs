using Microsoft.Extensions.Options;
using Ph.BasePackage.Webhooks;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Webhooks;

namespace Ph.Modules.Webhooks
{
    [WebhookEvent("Job Imported")]
    public class JobImportedEvent : WebhookEventBase<JobImportedNotification>
    {
        public JobImportedEvent(IWebhookFiringService webhookFiringService, IWebhookService webhookService, IOptionsMonitor<WebhookSettings> webhookSettings, IServerRoleAccessor serverRoleAccessor) : base(webhookFiringService, webhookService, webhookSettings, serverRoleAccessor)
        {
        }

        public override string Alias => nameof(JobImportedEvent);
    }
}
