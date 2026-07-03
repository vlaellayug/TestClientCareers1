using Microsoft.Extensions.DependencyInjection;
using Ph.Gts.Api.Services;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Routing;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Registers GTS related services for DI
    /// </summary>
    [IndexProvider(IndexProviderType.GTS)]
    public sealed class GtsJobComposer : IIndexProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.AddSingleton<IJobMapperService<GtsJobWithRelated>, GtsJobMapperService>();

            services.AddScoped<ICachedJobService, GtsDiskCachedJobService>();

            services.AddScoped<IJobSearchService<AzureJobResult>, GtsJobSearchService>();

            services.AddScoped<IRelatedJobsService, GtsRelatedJobsService>();

            services.AddScoped<IRecentlyViewedJobService, GtsRecentlyViewedJobService>();

            services.AddScoped<IJobXmlFeedService, GtsJobXmlFeedService>();

            services.AddScoped<IJobTrackingService, GtsJobTrackingService>();

            services.AddScoped<IJobSaveService, GtsJobSaveCookieService>();

            services.AddScoped<INotFoundService, GtsNotFoundService>();

            services.AddScoped<IJobRefRedirectService, GtsJobRefRedirectService>();

            services.AddScoped<IJobsToGradeService, GtsJobForGradingService>();

            services.AddSingleton<IServiceInfo, GtsServiceInfo>();

            builder.ContentFinders().InsertAfter<ContentFinderByUrl, GtsJobContentFinder>();
        }
    }
}
