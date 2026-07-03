using Microsoft.Extensions.DependencyInjection;
using Ph.Azure.Import.Services;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Routing;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Registers the Azure related job services with DI
    /// </summary>
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class AzureJobComposer : IIndexProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.AddSingleton<IJobMapperService<AzureJobWithRelated>, AzureJobMapperService>();

            services.AddSingleton<ICachedJobService, AzureDiskCachedJobService>();

            services.AddScoped<IJobSearchService<AzureJobResult>, AzureJobSearchService>();

            services.AddScoped<AzureJobSearchQueryBuilder>();

            services.AddSingleton<IRelatedJobsService, AzureRelatedJobsService>();

            services.AddScoped<IRecentlyViewedJobService, AzureRecentlyViewedJobService>();

            services.AddSingleton<IJobXmlFeedService, AzureJobXmlFeedService>();

            services.AddScoped<IJobSaveService, AzureJobSaveCookieService>();

            services.AddSingleton<IJobTrackingService, AzureJobTrackingService>();

            services.AddScoped<INotFoundService, AzureNotFoundService>();

            services.AddSingleton<IJobRefRedirectService, AzureJobRefRedirectService>();

            services.AddSingleton<IJobsToGradeService, AzureJobsForGradingService>();

            services.AddSingleton<IServiceInfo, AzureSearchServiceInfo>();

            services.AddScoped<IJobFacetService, AzureJobFacetService>();

            builder.ContentFinders().InsertAfter<ContentFinderByUrl, AzureJobContentFinder>();
        }
    }
}
