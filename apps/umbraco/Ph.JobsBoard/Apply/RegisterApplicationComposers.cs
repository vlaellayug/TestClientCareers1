using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.JobsBoard.Apply
{
    public sealed class RegisterApplicationComposers : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddTransient<IApplyPageProvider, WorkdayApplyPageProvider>();
            builder.Services.AddTransient<IApplyPageProvider, GreenhouseApplyPageProvider>();
            builder.Services.AddTransient<IApplyPageProvider, SuccessFactorsApplyPageProvider>();
            builder.Services.AddTransient<IApplyPageProvider, AshbyApplyPageProvider>();
            builder.Services.AddTransient<IApplyPageProvider, IcimsApplyPageProvider>();
            builder.Services.AddTransient<IApplyPageProvider, MockApplyPageProvider>();

            // Adds a notification when the content tree is rendering so we can remove certain nodes when application forms disabled
            builder.AddNotificationHandler<TreeNodesRenderingNotification, ApplicationTreeRenderingNotification>();
        }
    }
}
