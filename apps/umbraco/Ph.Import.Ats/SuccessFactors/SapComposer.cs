using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.EasyApply;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.SuccessFactors.EasyApply;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Rest;

namespace Ph.Import.Ats.SuccessFactors
{
    /// <summary>
    /// Registers SAP SuccessFactors Import services with DI. Uses Posting Service. Note that common services are registered in <see cref="ComposerCommon"/>
    /// </summary>
    [AtsProvider("SuccessFactors")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class SapComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "SuccessFactors");

            builder.Services.AddScoped<IExternalDataService<JobRequisition>, SapRequisitionService>();

            builder.Services.AddTransient<IContentMapperService<AzureJob, JobRequisition>, SapContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, JobRequisition>, SapManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, SapImportService<JobRequisition>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, SapLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, JobService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IAtsConfigService, SapConfigService>(ServiceLifetime.Transient);

            // Settings configuration and validation

            var section = builder.Config.GetPhSection(SuccessFactorsConfig.ConfigSectionName);
            builder.Services.AddOptions<SuccessFactorsConfig>().Bind(section).ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<SuccessFactorsConfig>, SuccessFactorsConfigValidator>();
            builder.Services
                .AddOptions<SuccessFactorsExtraFieldsConfig>()
                .Bind(builder.Config.GetPhSection(SuccessFactorsExtraFieldsConfig.ConfigSectionName))
                .ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<SuccessFactorsExtraFieldsConfig>, SuccessFactorsExtraFieldsConfigValidator>();

            // API authentication service registration based on config

            builder.Services.AddKeyedSingleton<ITokenService, ApiKeyTokenService>(SapAuthType.ApiKey);
            builder.Services.AddKeyedSingleton<ITokenService, BasicAuthTokenService>(SapAuthType.BasicAuth);

            builder.Services.AddKeyedScoped<ITokenService, OAuthTokenService>(SapAuthType.OAuth);
            builder.Services.AddKeyedScoped<ITokenService, OIDCAuthTokenService>(SapAuthType.OIDC);

            builder.Services.AddScoped<ITokenService>(sp =>
            {
                var cfg = sp.GetRequiredService<IOptionsSnapshot<SuccessFactorsConfig>>().Value;
                return sp.GetRequiredKeyedService<ITokenService>(cfg.AuthType);
            });

            // API services

            builder.Services.AddScoped<JobService>();
            builder.Services.AddScoped<PickListService>();
            builder.Services.AddScoped<VacancyService>();
            builder.Services.AddScoped<SapMetadataService>();
            builder.Services.AddScoped<ISuccessFactorsApplicationJobService>(sp => sp.GetRequiredService<JobService>());
            builder.Services.AddScoped<ISuccessFactorsPickListService>(sp => sp.GetRequiredService<PickListService>());
            builder.Services.AddScoped<ISuccessFactorsMetadataService>(sp => sp.GetRequiredService<SapMetadataService>());
            builder.Services.AddScoped<ISuccessFactorsSamlAssertionService, SuccessFactorsSamlAssertionService>();
            builder.Services.AddUnique<IIntegrationInfoService, SuccessFactorsIntegrationChecksService>(ServiceLifetime.Scoped);
            builder.Services.AddHostedService<SuccessFactorsMetadataWarmUpService>();

            // these can be replaced by mocks for testing

            builder.Services.AddScoped<ISapCandidateService, CandidateService>(); // checks and creates candidates
            builder.Services.AddScoped<ISapApplicationService, ApplicationService>(); // creates job applications

            builder.Services.AddScoped<IApplicationsService, ApplicationService>(); // for dashboard


            // REST client with policies

            builder.Services.AddHttpClient<SuccessFactorsRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompressionAndCookies());

            builder.Services.AddHttpClient<SuccessFactorsMetadataRestClient>(client =>
                {
                    client.Timeout = TimeSpan.FromMinutes(5);
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompressionAndCookies());

            builder.Services.AddTransient<SuccessFactorsApplicationFormBuilder>();
            builder.Services.AddTransient<SuccessFactorsApplicationSubmissionMapper>();
            builder.Services.AddTransient<IApplicationProviderAdapter, SuccessFactorsApplicationProviderAdapter>();
            builder.Services.AddTransient<IApplicationFormSource, SuccessFactorsDirectApplicationFormSource>();
        }
    }
}
