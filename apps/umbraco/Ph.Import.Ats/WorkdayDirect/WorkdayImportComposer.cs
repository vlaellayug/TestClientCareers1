using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Used to register the Workday services with DI.
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/using-ioc
    /// </remarks>
    [AtsProvider("WorkdayDirect")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class WorkdayImportComposer : IAtsProviderComposer
    {
        // You will need to specify the services that are used here

        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.Configure<ImportConfig>(x => x.DataSourceName = "Workday (Direct)");

            services.AddScoped<IExternalDataService<WorkdayJobGroup>, WorkdayVacancyService>();

            services.AddTransient<IContentMapperService<AzureJob, WorkdayJobGroup>, WorkdayContentMapperService>();

            services.AddTransient<IContentManagementService<AzureJob, WorkdayJobGroup>, WorkdayManagementService>();

            services.AddTransient<IImportService<AzureJob>, WorkdayImportService<WorkdayJobGroup>>();

            services.AddTransient<ILookupGenerationService<AzureJob>, WorkdayLookupGenerationService>();

            services.AddUnique<IAtsConfigService, WorkdayConfigService>(ServiceLifetime.Transient);

            services.AddUnique<IJobJsonService, JobService>(ServiceLifetime.Transient);

            services.AddUnique<IIntegrationInfoService, IntegrationChecksService>(ServiceLifetime.Transient);

            //services.AddUnique<IRawAtsResponseService, WorkdayVacancyService>(ServiceLifetime.Transient);
        }
    }
}
