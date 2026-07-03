using Google.Cloud.Talent.V4;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Runner;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Ats
{
    /// <summary>
    /// This registers the GTS specific services. Note we inherit from <see cref="IIndexProviderComposer"/> to dynamically resolve these based on configuration.
    /// </summary>
    [ComposeAfter(typeof(ComposerCommon))]
    [IndexProvider(IndexProviderType.GTS)]
    public sealed class GtsComposerCommon : IIndexProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddTransient<IUrlGenerator<Job>, GtsJobUrlGenerator>(); // this generates job URLs for Azure jobs

            builder.Services.AddSingleton<ILocationMapperService, GtsLocationMapperService>(); // optional service that can map location data

            builder.Services.AddTransient<ISiteMapXmlService<Job>, GtsSiteMapXmlService>(); // generates the XML sitemap with the Azure jobs

            builder.Services.AddSingleton<ICacheManagementService<Job>, GtsCacheManagementService>(); // manages cached jobs etc.

            builder.Services.AddTransient<IDashboardContentService, GtsVacanciesDashboardService>(); // used to populate the Vacancies dashboard

            builder.Services.AddTransient<IDashboardMaintenanceService, GtsMaintenanceDashboardService>(); // used to integrate with the maintenance dashboard

            builder.Services.AddSingleton<IValidIdentifierService, GtsValidIdentifierService>(); // used to valide GTS requisition IDs

            builder.Services.AddTransient<IImportRunner, GtsImportRunner>(); // GTS specific import runner

            builder.Services.AddTransient<ILookupStartupRunner, GtsStartupComponent>(); // GTS specific start up component
        }
    }
}