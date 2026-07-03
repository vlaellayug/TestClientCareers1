using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims;
using Ph.Ats.Icims.Config;
using Ph.Ats.Icims.EasyApply;
using Ph.Ats.Icims.HttpRest;
using Ph.Ats.Icims.Models;
using Ph.Ats.Icims.Services;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.Icims.EasyApply;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Rest;

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// Registers iCIMS ATS services with DI. Common services are registered in
    /// <see cref="ComposerCommon"/> and <see cref="AzureComposerCommon"/>.
    /// </summary>
    [AtsProvider("Icims")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class IcimsComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "Icims");

            builder.Services.Configure<IcimsConfig>(builder.Config.GetPhSection(IcimsConfig.ConfigSectionName));

            builder.Services.AddScoped<IIcimsJobBoardService, IcimsJobBoardService>();

            builder.Services.AddScoped<IExternalDataService<IcimsJob>, IcimsVacancyService>();
            builder.Services.AddUnique<IImportCapabilitiesService, IcimsImportCapabilitiesService>(ServiceLifetime.Singleton);
            builder.Services.AddTransient<IContentMapperService<AzureJob, IcimsJob>, IcimsContentMapperService>();
            builder.Services.AddTransient<IContentManagementService<AzureJob, IcimsJob>, IcimsManagementService>();
            builder.Services.AddTransient<IImportService<AzureJob>, IcimsImportService<IcimsJob>>();
            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, IcimsLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, IcimsJobBoardService>(ServiceLifetime.Transient);
            builder.Services.AddUnique<IAtsConfigService, IcimsJobBoardService>(ServiceLifetime.Transient);
            builder.Services.AddUnique<IRawAtsResponseService, IcimsJobBoardService>(ServiceLifetime.Transient);
            builder.Services.AddUnique<IIntegrationInfoService, IcimsIntegrationChecksService>(ServiceLifetime.Transient);

            builder.Services.AddSingleton<IcimsOAuthTokenService>();

            builder.Services.AddHttpClient<IcimsRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(_ => HttpPolicies.AddClientHandlerWithCompression());

            // --- EasyApply registrations ---
            builder.Services.Configure<IcimsEasyApplyConfig>(
                builder.Config.GetPhSection($"{IcimsConfig.ConfigSectionName}:{IcimsEasyApplyConfig.ConfigSectionName}"));
            builder.Services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IValidateOptions<IcimsEasyApplyConfig>, IcimsEasyApplyConfigValidator>());

            builder.Services.AddScoped<IIcimsApplicationService, IcimsApplicationService>();

            builder.Services.AddTransient<IcimsApplicationFormBuilder>();
            builder.Services.AddTransient<IcimsApplicationSubmissionMapper>();
            builder.Services.AddTransient<IApplicationProviderAdapter, IcimsApplicationProviderAdapter>();
            builder.Services.AddTransient<IApplicationFormSource, IcimsDirectApplicationFormSource>();
        }
    }
}
