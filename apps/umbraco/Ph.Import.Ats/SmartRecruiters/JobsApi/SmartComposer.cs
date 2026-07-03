using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.Ats.SmartRecruiters.Models.Json.JobsApi;
using Ph.Ats.SmartRecruiters.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Rest;

namespace Ph.Import.Ats.SmartRecruiters.JobsApi
{
    /// <summary>
    /// Registers SmartRecruiters Import services with DI. Uses JobsApi Service. Note that common services are registered in <see cref="ComposerCommon"/>
    /// See https://developers.smartrecruiters.com/reference/job-api
    /// </summary>
    [AtsProvider("SmartRecruitersJobsApi")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class SmartComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "SmartRecruiters");

            builder.Services.AddScoped<ITokenService, OAuthTokenService>();

            // or you can use API key instead

            //builder.Services.AddScoped<ITokenService, Ph.SmartRecruiters.HttpRest.ApiKeyTokenService>();

            builder.Services.AddScoped<JobsService>();

            builder.Services.AddScoped<SmartRecruitersVacancyService>();
            builder.Services.AddScoped<IExternalDataService<JobDetail>>(sp => sp.GetRequiredService<SmartRecruitersVacancyService>());
            builder.Services.AddScoped<IExternalDataWithSignals<JobDetail>>(sp => sp.GetRequiredService<SmartRecruitersVacancyService>());

            builder.Services.AddUnique<IImportCapabilitiesService, SmartRecruitersImportCapabilitiesService>(ServiceLifetime.Singleton);

            builder.Services.AddTransient<IContentMapperService<AzureJob, JobDetail>, SmartContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, JobDetail>, SmartRecruitersManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, SmartImportService<JobDetail>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, SmartLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, JobsService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IAtsConfigService, JobsService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IIntegrationInfoService, JobsServiceIntegrationChecks>(ServiceLifetime.Transient);
        }
    }
}
