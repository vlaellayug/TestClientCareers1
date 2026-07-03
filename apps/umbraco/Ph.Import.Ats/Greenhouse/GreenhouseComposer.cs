using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.Greenhouse.Models;
using Ph.Ats.Greenhouse.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Rest;
using Ph.BasePackage.Extensions;
using Microsoft.Extensions.Hosting;
using Ph.Ats.Greenhouse;
using Ph.Ats.Greenhouse.EasyApply;
using Ph.Ats.Greenhouse.HttpRest;
using Microsoft.AspNetCore.Hosting;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.Greenhouse.EasyApply;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// Registers Greenhouse Azure Import services with DI.
    /// Note that common services are registered in <see cref="ComposerCommon"/> and <see cref="AzureComposerCommon"/>.
    /// Note we inherit from <see cref="IAtsProviderComposer"/> now.
    /// </summary>
    [AtsProvider("Greenhouse")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class GreenhouseComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "Greenhouse");

            builder.Services.AddScoped<IGreenhouseJobBoardService, GreenhouseJobBoardService>();

            builder.Services.AddScoped<HarvestService>();

            builder.Services.AddScoped<JobDataService>();

            builder.Services.AddScoped<GreenhouseListService>();

            builder.Services.AddScoped<IExternalDataService<GreenhouseJob>, GreenhouseVacancyService>();

            builder.Services.AddTransient<IContentMapperService<AzureJob, GreenhouseJob>, GreenhouseContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, GreenhouseJob>, GreenhouseManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, GreenhouseImportService<GreenhouseJob>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, GreenhouseLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, GreenhouseJobBoardService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IAtsConfigService, GreenhouseJobBoardService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IRawAtsResponseService, GreenhouseJobBoardService>(ServiceLifetime.Transient);

            builder.Services.Configure<GreenhouseConfig>(builder.Config.GetPhSection(GreenhouseConfig.ConfigSectionName));
            builder.Services.Configure<HarvestConfig>(builder.Config.GetPhSection(HarvestConfig.ConfigSectionName));

            builder.Services.AddScoped<HarvestTokenService>();
            builder.Services.AddScoped<JobBoardApiKeyService>();
            builder.Services.AddScoped<GreenhouseListService>();

            builder.Services.AddHttpClient<JobBoardRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());

            builder.Services.AddHttpClient<HarvestRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());

            builder.Services.AddTransient<IApplicationProviderAdapter, GreenhouseApplicationProviderAdapter>();
            builder.Services.AddTransient<GreenhouseApplicationFormBuilder>();
            builder.Services.AddTransient<GreenhouseApplicationSubmissionMapper>();
            builder.Services.AddTransient<IApplicationFormSource, GreenhouseDirectApplicationFormSource>();
        }
    }
}
