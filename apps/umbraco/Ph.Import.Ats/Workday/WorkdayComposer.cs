using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.Workday;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.Import.Ats.Workday
{
    /// <summary>
    /// Used to register the Workday services for Azure Search with DI.
    /// Note that common services are registered in <see cref="ComposerCommon"/> and <see cref="AzureComposerCommon"/>.
    /// Note we inherit from <see cref="IAtsProviderComposer"/> now.
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/using-ioc
    /// </remarks>
    [AtsProvider("Workday")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class WorkdayComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.Configure<ImportConfig>(x => { x.DataSourceName = "Workday"; x.CheckForDuplicateJobs = true; });
            services.AddWorkdayReportServices(builder.Config, WorkdayReportClientPreference.PreferXml);

            services.AddScoped<IExternalDataService<WorkdayImportModel>, WorkdayVacancyService>();
            services.AddTransient<IContentMapperService<AzureJob, WorkdayImportModel>, WorkdayContentMapperService>();
            services.AddTransient<IContentManagementService<AzureJob, WorkdayImportModel>, WorkdayManagementService>();
            services.AddTransient<IImportService<AzureJob>, WorkdayImportService<WorkdayImportModel>>();
            services.AddTransient<ILookupGenerationService<AzureJob>, WorkdayLookupGenerationService>();

            services.AddUnique<IApplicationUrlService, WorkdayApplicationUrlService>();
            services.AddUnique<IIntegrationInfoService, WorkdayIntegrationCheckService>(ServiceLifetime.Transient);
        }
    }
}
