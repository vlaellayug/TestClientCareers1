using Microsoft.Extensions.DependencyInjection;
using Ph.Azure.Import.Services;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Runner;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Ats
{
    /// <summary>
    /// This registers the Azure Search specific services. Note we inherit from <see cref="IIndexProviderComposer"/>.
    /// </summary>
    [ComposeAfter(typeof(ComposerCommon))]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class AzureComposerCommon : IIndexProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddTransient<IUrlGenerator<AzureJob>, AzureJobUrlGenerator>(); // this generates job URLs for Azure jobs

            builder.Services.AddSingleton<ILocationMapperService, AzureLocationMapperService>(); // optional service that can map location data

            builder.Services.AddTransient<ISiteMapXmlService<AzureJob>, AzureSiteMapXmlService>(); // generates the XML sitemap with the Azure jobs

            builder.Services.AddSingleton<ICacheManagementService<AzureJob>, AzureJobCacheManagementService>(); // manages cached jobs etc.

            builder.Services.AddTransient<IDashboardContentService, AzureVacanciesDashboardService>(); // used to populate the Vacancies dashboard

            builder.Services.AddTransient<IDashboardMaintenanceService, AzureMaintenanceDashboardService>(); // used to integrate with the maintenance dashboard

            builder.Services.AddSingleton<IValidIdentifierService, AzureValidIdentifierService>(); // used to valide Azure keys

            builder.Services.AddTransient<IImportRunner, AzureImportRunner>(); // used to run the import for Azure

            builder.Services.AddTransient<ILookupStartupRunner, AzureStartupComponent>(); // runs on start-up
        }
    }
}