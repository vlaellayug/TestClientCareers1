using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.Rest;
using Umbraco.Cms.Core.Composing;
using Microsoft.Extensions.Hosting;
using Ph.Ats.Lever.HttpRest;

namespace Ph.Ats.Lever
{
    /// <summary>
    /// Registers REST services with DI
    /// </summary>
    internal sealed class RestComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<LeverConfig>(builder.Config.GetPhSection(LeverConfig.ConfigSectionName));

            builder.Services.AddHttpClient<LeverRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler((f, _) =>
                {
                    var env = f.GetRequiredService<IWebHostEnvironment>();
                    return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
                })
                .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());
        }
    }
}
