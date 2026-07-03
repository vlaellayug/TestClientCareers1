using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration; // Required for .Get<T>()
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Api.Gem.HttpRest;
using Ph.EasyApply.Api.Gem.Services;
using Ph.Rest;
using Umbraco.Cms.Core.Composing;

namespace Ph.EasyApply.Api.Gem
{
    /// <summary>
    /// Registers the Gem services with the DI container.
    /// </summary>
    public sealed class GemComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Get the configuration section
            var gemConfigSection = builder.Config.GetPhSection(GemConfig.ConfigSectionName);

            // Bind it immediately to a GemConfig object to read the values now
            var gemConfig = gemConfigSection.Get<GemConfig>();

            // Register the config for IOptions<GemConfig> usage later
            builder.Services.Configure<GemConfig>(gemConfigSection);

            builder.Services.AddScoped<GemApiKeyTokenService>();

            builder.Services.AddHttpClient<GemRestClient>()
              .SetHandlerLifetime(TimeSpan.FromMinutes(5))
              .AddPolicyHandler((f, _) =>
              {
                  var env = f.GetRequiredService<IWebHostEnvironment>();
                  return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
              })
              .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());

            builder.Services.AddScoped<GemUserService>();

            // Conditional Registration
            if (gemConfig is not null && gemConfig.UseFakeService)
            {
                // Register the Fake implementation
                builder.Services.AddScoped<ICandidateCrmService, FakeCandidateCrmService>();
            }
            else
            {
                // Register the Real implementation
                // We register the concrete class first if you need to inject GemCandidateService directly elsewhere
                builder.Services.AddScoped<GemCandidateService>();

                // Map the interface to the real implementation
                builder.Services.AddScoped<ICandidateCrmService, GemCandidateService>();
            }
        }
    }
}