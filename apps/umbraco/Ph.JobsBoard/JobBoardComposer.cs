using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Core.Localization;
using Ph.Import.Core.Services;
using Ph.JobsBoard.Apply;
using Ph.JobsBoard.Language;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Composers.Notifications;
using Ph.Modules.Language;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.JobsBoard
{
    /// <summary>
    /// Registers common JobBoard services and notifications.
    /// </summary>
    public sealed class JobBoardComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddSingleton<IJobBoardSiteService, JobBoardSiteService>();
            builder.Services.AddSingleton<IJobBoardDataService, JobBoardDataService>();
            builder.Services.AddScoped<JobCategoryService>();
            builder.Services.AddSingleton<IRelatedContentService, RelatedContentService>();
            builder.Services.AddTransient<IOriginDetectionService, OriginDetectionService>();
            builder.Services.AddMemoryCache();
            builder.Services.AddTransient<IApplicationFormContentProvider, UmbracoApplicationFormContentProvider>();
            builder.Services.AddSingleton<IApplicationDataService, ApplicationDataService>();

            // Multilingual support — defaults are no-op / pass-through. Sites that need
            // translated lookups override IJobLookupTranslator with their own implementation.
            builder.Services.AddSingleton<IJobResultLocalizer, JobResultLocalizer>();
            builder.Services.AddSingleton<IAdditionalDetailsBuilder, AdditionalDetailsBuilder>();
            builder.Services.AddSingleton<ILookupLabelResolver, LookupLabelResolver>();
            builder.Services.TryAddSingleton<IJobLookupTranslator, NullJobLookupTranslator>();

            // Per-closed-generic singleton so each ImportServiceBase<T,N> type keeps its own 6-hour throttle window.
            builder.Services.AddSingleton(typeof(IImportErrorThrottle<,>), typeof(ImportErrorThrottle<,>));

            builder
                .AddNotificationHandler<TreeNodesRenderingNotification, ApplicationTreeRenderingNotification>()
                .AddNotificationHandler<SendingContentNotification, OnDisableJobBoardSlug>();
        }
    }
}
