using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.BasePackage.Extensions;
using Ph.Rest;
using Umbraco.Cms.Core.Composing;

namespace Ph.Ats.SmartRecruiters
{
    /// <summary>
    /// Registers REST services with DI
    /// </summary>
    internal sealed class RestComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<SmartConfig>(builder.Config.GetPhSection(SmartConfig.ConfigSectionName));

            builder.Services.AddHttpClient<SmartRestClient>()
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
