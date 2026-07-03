using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Ashby;
using Ph.Ats.Ashby.EasyApply;
using Ph.Ats.Ashby.HttpRest;
using Ph.Ats.Ashby.Models;
using Ph.Ats.Ashby.Services;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.Ashby.EasyApply;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Rest;

namespace Ph.Import.Ats.Ashby
{
    /// <summary>
    /// Registers Ashby Azure Import services with DI.
    /// </summary>
    [AtsProvider("Ashby")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class AshbyComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "Ashby");

            builder.Services.AddScoped<IAshbyJobBoardService, AshbyJobBoardService>();

            builder.Services.AddScoped<IApplicationsService, AshbyApplicationsService>();

            // Register the real form service as a concrete class so the dry-run wrapper can take it as a dependency.
            builder.Services.AddScoped<AshbyFormService>();

            // IAshbyFormService resolves to either the real service or the dry-run wrapper, decided per-scope
            // based on AshbyConfig.DryRunSubmissions and the hosting environment. The wrapper is only honoured
            // outside production so a stray flag in committed config can't suppress real submissions.
            builder.Services.AddScoped<IAshbyFormService>(sp =>
            {
                var config = sp.GetRequiredService<IOptions<AshbyConfig>>().Value;
                var env = sp.GetRequiredService<IWebHostEnvironment>();
                var real = sp.GetRequiredService<AshbyFormService>();

                if (config.DryRunSubmissions && !env.IsProduction())
                {
                    var logger = sp.GetRequiredService<ILogger<AshbyDryRunFormService>>();
                    logger.LogWarning("Ashby DRY RUN mode is active — application submissions will be suppressed.");
                    return new AshbyDryRunFormService(real, logger);
                }

                return real;
            });

            builder.Services.AddScoped<IExternalDataService<AshbyJob>, AshbyVacancyService>();

            builder.Services.AddUnique<IImportCapabilitiesService, AshbyImportCapabilitiesService>(ServiceLifetime.Singleton);

            builder.Services.AddTransient<IContentMapperService<AzureJob, AshbyJob>, AshbyContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, AshbyJob>, AshbyManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, AshbyImportService<AshbyJob>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, AshbyLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, AshbyJobBoardService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IAtsConfigService, AshbyJobBoardService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IRawAtsResponseService, AshbyJobBoardService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IIntegrationInfoService, AshbyIntegrationChecksService>(ServiceLifetime.Transient);

            builder.Services.Configure<AshbyConfig>(builder.Config.GetPhSection(AshbyConfig.ConfigSectionName));

            builder.Services.AddScoped<AshbyTokenService>();

            builder.Services.AddHttpClient<AshbyRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());

            // EasyApply registrations
            builder.Services.AddTransient<AshbyApplicationFormBuilder>();
            builder.Services.AddTransient<AshbyApplicationSubmissionMapper>();
            builder.Services.AddTransient<IApplicationProviderAdapter, AshbyApplicationProviderAdapter>();
            builder.Services.AddTransient<IApplicationFormSource, AshbyDirectApplicationFormSource>();
        }
    }
}
