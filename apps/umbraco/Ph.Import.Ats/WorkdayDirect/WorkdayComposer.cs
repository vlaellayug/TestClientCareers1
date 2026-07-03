using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Auth;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.EasyApply;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Services;
using Ph.Ats.WorkdayDirect.Services.Mocks;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.WorkdayDirect.EasyApply;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Adds services to DI, including the Workday SOAP and REST clients, OAuth authentication handler, and other services required for Workday integration.
    /// </summary>
    [AtsProvider("WorkdayDirect")]
    public class WorkdayComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services
                .AddOptions<WorkdayConfig>()
                .Bind(builder.Config.GetPhSection(WorkdayConfig.ConfigSectionName))
                .ValidateOnStart(); // ensures Validate(...) runs before the app serves requests

            // Wire the combined setup class for both interfaces
            builder.Services.AddSingleton<IValidateOptions<WorkdayConfig>, WorkdayConfigSetup>();
            builder.Services.AddSingleton<IPostConfigureOptions<WorkdayConfig>, WorkdayConfigSetup>();

            // Register our HttpClients with the DI container

            builder.Services.AddSingleton<IWorkdayAuthService, WorkdayAuthService>(); // Register the OAuth authentication service
            builder.Services.AddSingleton<IWorkdayRequestThrottle, WorkdayRequestThrottle>();
            builder.Services.AddTransient<WorkdayRequestThrottleHandler>();
            builder.Services.AddTransient<WorkdayBearerTokenHandler>(); // Register the OAuth token handler used by the SOAP client

            // Register a named HTTP client for authentication (OAuth)

            builder.Services.AddHttpClient(WorkdayAuth.HttpClientName)
                .ConfigureHttpClient((sp, client) =>
                {
                    var cfg = sp.GetRequiredService<IOptions<WorkdayConfig>>().Value;
                    client.BaseAddress = cfg.Endpoints.OAuthTokenEndpoint;
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json));
                    AddDefaultAcceptEncodingHeaders(client);
                    client.Timeout = TimeSpan.FromSeconds(30);
                })
                        // replace the default handler with one that auto‐decompresses
                        .ConfigurePrimaryHttpMessageHandler(() =>
                new HttpClientHandler
                {
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli
                })
            .AddHttpMessageHandler<WorkdayRequestThrottleHandler>()
            .AddPolicyHandler((sp, _) =>
            {
                var env = sp.GetRequiredService<IWebHostEnvironment>();
                return !env.IsDevelopment()
                    ? WorkdayHttpResiliencePolicies.CreateRetryPolicy(
                        sp.GetRequiredService<ILoggerFactory>().CreateLogger("WorkdayAuthHttpClient"),
                        sp.GetRequiredService<IOptions<WorkdayConfig>>().Value.Resilience,
                        "Auth")
                    : Polly.Policy.NoOpAsync<HttpResponseMessage>();
            })
            .AddPolicyHandler((sp, _) =>
            {
                var env = sp.GetRequiredService<IWebHostEnvironment>();
                return !env.IsDevelopment()
                    ? WorkdayHttpResiliencePolicies.CreateCircuitBreakerPolicy(
                        sp.GetRequiredService<ILoggerFactory>().CreateLogger("WorkdayAuthHttpClient"),
                        "Auth")
                    : Polly.Policy.NoOpAsync<HttpResponseMessage>();
            })
            .AddPolicyHandler((sp, _) =>
            {
                var env = sp.GetRequiredService<IWebHostEnvironment>();
                return !env.IsDevelopment() ? WorkdayHttpResiliencePolicies.CreateTimeoutPolicy() : Polly.Policy.NoOpAsync<HttpResponseMessage>();
            });

            // Register the Workday SOAP client

            builder.Services
                .Configure<WorkdayConfig>(builder.Config.GetPhSection(WorkdayConfig.ConfigSectionName))
                .AddHttpClient<ISoapClient, WorkdaySoapClient>((sp, httpClient) =>
                {
                    var cfg = sp.GetRequiredService<IOptions<WorkdayConfig>>().Value;
                    httpClient.BaseAddress = cfg.Endpoints.SoapBase;  // << single base
                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Text.Xml));
                    AddDefaultAcceptEncodingHeaders(httpClient);
                })
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli })
                .AddHttpMessageHandler<WorkdayBearerTokenHandler>()
                .AddHttpMessageHandler<WorkdayRequestThrottleHandler>()
                .AddPolicyHandler((sp, _) =>
                {
                    var env = sp.GetRequiredService<IHostEnvironment>();
                    return !env.IsDevelopment()
                        ? WorkdayHttpResiliencePolicies.CreateRetryPolicy(
                            sp.GetRequiredService<ILogger<WorkdaySoapClient>>(),
                            sp.GetRequiredService<IOptions<WorkdayConfig>>().Value.Resilience,
                            "SOAP")
                        : Polly.Policy.NoOpAsync<HttpResponseMessage>();
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var env = sp.GetRequiredService<IHostEnvironment>();
                    return !env.IsDevelopment()
                        ? WorkdayHttpResiliencePolicies.CreateCircuitBreakerPolicy(sp.GetRequiredService<ILogger<WorkdaySoapClient>>(), "SOAP")
                        : Polly.Policy.NoOpAsync<HttpResponseMessage>();
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var env = sp.GetRequiredService<IHostEnvironment>();
                    return !env.IsDevelopment() ? WorkdayHttpResiliencePolicies.CreateTimeoutPolicy() : Polly.Policy.NoOpAsync<HttpResponseMessage>();
                });

            // Register the Workday REST client

            builder.Services
                .AddHttpClient<IWorkdayRestClient, WorkdayRestClient>((sp, httpClient) =>
                {
                    // Leave BaseAddress unset here; each call can target the needed REST family base using cfg.Endpoints.RestBase(...)
                    AddDefaultAcceptEncodingHeaders(httpClient);
                })
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli })
                .AddHttpMessageHandler<WorkdayBearerTokenHandler>()
                .AddHttpMessageHandler<WorkdayRequestThrottleHandler>()
                .AddPolicyHandler((sp, _) =>
                {
                    var env = sp.GetRequiredService<IHostEnvironment>();
                    return !env.IsDevelopment()
                        ? WorkdayHttpResiliencePolicies.CreateRetryPolicy(
                            sp.GetRequiredService<ILogger<WorkdayRestClient>>(),
                            sp.GetRequiredService<IOptions<WorkdayConfig>>().Value.Resilience,
                            "REST")
                        : Polly.Policy.NoOpAsync<HttpResponseMessage>();
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var env = sp.GetRequiredService<IHostEnvironment>();
                    return !env.IsDevelopment()
                        ? WorkdayHttpResiliencePolicies.CreateCircuitBreakerPolicy(sp.GetRequiredService<ILogger<WorkdayRestClient>>(), "REST")
                        : Polly.Policy.NoOpAsync<HttpResponseMessage>();
                })
                .AddPolicyHandler((sp, _) =>
                {
                    var env = sp.GetRequiredService<IHostEnvironment>();
                    return !env.IsDevelopment() ? WorkdayHttpResiliencePolicies.CreateTimeoutPolicy() : Polly.Policy.NoOpAsync<HttpResponseMessage>();
                });

            // Register the other services we need

            builder.Services.AddScoped<IApplicantSourceService, ApplicantSourceService>();
            builder.Services.AddScoped<IPersonalDataSettingsProvider, PersonalDataSettingsProvider>();
            builder.Services.AddSingleton<IXmlTemplateLoader, FileXmlTemplateLoader>();
            builder.Services.AddScoped<IWorkdayRecruitingService, RecruitingService>();
            builder.Services.AddScoped<ICandidateDataService, WorkdayCandidateDataService>(); // overrides the default no-op registered in ComposerCommon
            builder.Services.AddScoped<IWorkdayHumanResourcesService, HumanResourcesService>();
            builder.Services.AddScoped<IWorkdayIntegrationsService, IntegrationsService>();
            builder.Services.AddScoped<IJobService, JobService>();
            builder.Services.AddScoped<IQuestionnaireService, QuestionnaireService>();
            builder.Services.AddScoped<IJobPostingSupplementaryService, JobPostingSupplementaryService>();
            builder.Services.AddScoped<IApplicationRequestCreator, ApplicationRequestCreator>();
            builder.Services.AddScoped<IWorkdayLookupService, WorkdayLookupService>();
            builder.Services.AddScoped<IRawLookupGenerationService<WorkdayJobGroup>, WorkdayRawLookupGenerationService>();

            builder.Services.AddScoped<IWorkdayApplicationService, ApplicationService>(); // can be replaced with a mock for testing

            builder.Services.AddTransient<WorkdayApplicationFormBuilder>();
            builder.Services.AddTransient<WorkdayApplicationSubmissionMapper>();
            builder.Services.AddTransient<IApplicationProviderAdapter, WorkdayDirectApplicationProviderAdapter>();
            builder.Services.AddTransient<IApplicationFormSource, WorkdayAzureApplicationFormSource>();
        }

        /// <summary>
        /// Adds default Accept-Encoding headers to the HTTP client to support gzip, deflate, and Brotli compression.
        /// </summary>
        /// <param name="httpClient">The HTTP client to add the headers to</param>
        private static void AddDefaultAcceptEncodingHeaders(HttpClient httpClient)
        {
            httpClient.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
            httpClient.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("deflate"));
            httpClient.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        }

    }
}
