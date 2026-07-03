using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ph.Ats.Workday.HttpRest;
using Ph.Ats.Workday.Services;
using Ph.Ats.Workday.Services.Auth;
using Ph.Ats.Workday.Services.Json;
using Ph.Ats.Workday.Services.Xml;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Rest;

namespace Ph.Ats.Workday
{
    /// <summary>
    /// Used to add the Workday report services to the dependency injection container. This is the main entry point for integrating with Workday ATS. 
    /// It configures the necessary services and clients based on the provided configuration and preferences. The services added here include the job service, report client, authentication services, and mappers for both XML and JSON report formats. 
    /// The method also sets up HTTP clients with appropriate timeouts and retry policies for connecting to Workday when using HTTP-based report retrieval modes.
    /// </summary>
    public static class WorkdayServiceCollectionExtensions
    {
        public static IServiceCollection AddWorkdayReportServices(this IServiceCollection services, IConfiguration configuration, WorkdayReportClientPreference preference)
        {
            services.Configure<WorkdayAtsConfig>(configuration.GetPhSection(WorkdayAtsConfig.ConfigSectionName));

            var workdayConfig = configuration.GetPhSection(WorkdayAtsConfig.ConfigSectionName).Get<WorkdayAtsConfig>()
                ?? throw new InvalidOperationException("You need to add the Workday configuration to the Ph.Creative:Workday section of appSettings.json when integrating with Workday ATS. Once you've done this restart the site.");

            return services.AddWorkdayReportServices(workdayConfig, preference);
        }

        /// <summary>
        /// Adds the necessary services for integrating with Workday ATS to the dependency injection container. This includes services for handling job data, report retrieval, authentication, and mapping of report data. 
        /// The specific services and clients registered depend on the configuration provided in the WorkdayAtsConfig object and the client's preference for report format (XML or JSON). 
        /// The method also configures HTTP clients with appropriate timeouts and retry policies for connecting to Workday when using HTTP-based report retrieval modes.
        /// </summary>
        /// <param name="services">The service collection to which the Workday services will be added.</param>
        /// <param name="workdayConfig">The configuration settings for Workday ATS integration.</param>
        /// <param name="preference">The client's preference for report format (XML or JSON) when using OAuth authentication.</param>
        /// <returns>The updated service collection with Workday services added.</returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static IServiceCollection AddWorkdayReportServices(this IServiceCollection services, WorkdayAtsConfig workdayConfig, WorkdayReportClientPreference preference)
        {
            ArgumentNullException.ThrowIfNull(workdayConfig);

            services.AddScoped<JsonJobMapperService>();
            services.AddScoped<XmlJobMapperService>();
            services.AddScoped<IWorkdayJobService, WorkdayJobService>();
            services.AddUnique<IAtsConfigService, WorkdayJobService>(ServiceLifetime.Transient);
            services.AddUnique<IRawAtsResponseService, WorkdayJobService>(ServiceLifetime.Transient);

            var mode = workdayConfig.GetReportClientMode(preference);
            workdayConfig.ValidateFor(mode);

            switch (mode)
            {
                case WorkdayReportClientMode.XmlFile:
                    services.AddTransient<IWorkdayReportClient, XmlFileService>();
                    break;

                case WorkdayReportClientMode.XmlHttpBasic:
                    services.AddScoped<IWorkdayRequestAuthenticator, BasicWorkdayRequestAuthenticator>();
                    AddXmlHttpClient(services, workdayConfig.TimeoutMinutes);
                    break;

                case WorkdayReportClientMode.XmlHttpOAuth:
                    services.AddScoped<ITokenService, WorkdayOAuthTokenService>();
                    services.AddScoped<IWorkdayRequestAuthenticator, OAuthWorkdayRequestAuthenticator>();
                    AddXmlHttpClient(services, workdayConfig.TimeoutMinutes);
                    break;

                case WorkdayReportClientMode.JsonHttpOAuth:
                    services.AddScoped<ITokenService, WorkdayOAuthTokenService>();
                    AddJsonHttpClient(services, workdayConfig.TimeoutMinutes);
                    services.AddScoped<IWorkdayReportClient, JsonHttpService>();
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported Workday report mode {mode}");
            }

            return services;
        }

        private static void AddXmlHttpClient(IServiceCollection services, int timeoutMinutes)
        {
            services.AddHttpClient<IWorkdayReportClient, XmlHttpService>(client =>
            {
                client.Timeout = TimeSpan.FromMinutes(timeoutMinutes);
            })
            .SetHandlerLifetime(TimeSpan.FromMinutes(timeoutMinutes))
            .AddPolicyHandler((f, _) =>
            {
                var env = f.GetRequiredService<IWebHostEnvironment>();
                return env.IsProduction() ? HttpPolicies.RetryPolicy(productionDelays) : HttpPolicies.RetryPolicy(developmentDelays);
            })
            .ConfigurePrimaryHttpMessageHandler(_ => HttpPolicies.AddClientHandlerWithCompression());
        }

        private static void AddJsonHttpClient(IServiceCollection services, int timeoutMinutes)
        {
            services.AddHttpClient<WorkdayRestClient>(client =>
            {
                client.Timeout = TimeSpan.FromMinutes(timeoutMinutes);
            })
            .SetHandlerLifetime(TimeSpan.FromMinutes(timeoutMinutes))
            .AddPolicyHandler((f, _) =>
            {
                var env = f.GetRequiredService<IWebHostEnvironment>();
                return env.IsProduction() ? HttpPolicies.RetryPolicy(productionDelays) : HttpPolicies.RetryPolicy(developmentDelays);
            })
            .ConfigurePrimaryHttpMessageHandler(_ => HttpPolicies.AddClientHandlerWithCompression());
        }

        private static readonly TimeSpan[] developmentDelays =
        [
            TimeSpan.FromSeconds(1)
        ];

        private static readonly TimeSpan[] productionDelays =
        [
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(3)
        ];
    }
}
