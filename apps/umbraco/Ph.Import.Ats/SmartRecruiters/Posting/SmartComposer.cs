using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.SmartRecruiters.Models.Json.Posting;
using Ph.Ats.SmartRecruiters.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Rest;

namespace Ph.Import.Ats.SmartRecruiters.Posting
{
    /// <summary>
    /// Registers SmartRecruiters Import services with DI. Uses Posting Service. Note that common services are registered in <see cref="ComposerCommon"/>
    /// </summary>
    [AtsProvider("SmartRecruiters")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class SmartComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "SmartRecruiters");

            builder.Services.AddScoped<ITokenService, EmptyTokenService>();

            builder.Services.AddScoped<PostingService>();

            builder.Services.AddScoped<SmartRecruitersVacancyService>();
            builder.Services.AddScoped<IExternalDataService<PostingDetail>>(sp => sp.GetRequiredService<SmartRecruitersVacancyService>());

            builder.Services.AddTransient<IContentMapperService<AzureJob, PostingDetail>, SmartContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, PostingDetail>, SmartRecruitersManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, SmartImportService<PostingDetail>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, SmartLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, PostingService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IAtsConfigService, PostingService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IIntegrationInfoService, PostingServiceInegrationChecks>(ServiceLifetime.Transient);
        }
    }
}
