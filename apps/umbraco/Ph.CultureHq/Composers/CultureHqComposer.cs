using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Extensions;
using Ph.CultureHq.HttpRest;
using Ph.CultureHq.Services;
using Ph.Rest;
using Umbraco.Cms.Core.Composing;

namespace Ph.CultureHq.Composers
{
    /// <summary>
    /// Registers the CultureHQ configuration, REST client, and stories client with DI.
    /// </summary>
    public sealed class CultureHqComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Fail fast at startup if the token or organisation is missing.
            builder.Services
                .AddOptions<CultureHqConfig>()
                .Bind(builder.Config.GetPhSection(CultureHqConfig.ConfigSectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddSingleton<CultureHqTokenService>();

            builder.Services.AddHttpClient<CultureHqRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(_ => HttpPolicies.AddClientHandlerWithCompression());

            builder.Services.AddScoped<ICultureHqStoriesClient, CultureHqStoriesClient>();
        }
    }
}
