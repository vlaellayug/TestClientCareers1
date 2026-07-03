using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Extensions;
using Ph.Beamery.Api.HttpRest;
using Ph.Beamery.Api.Services;
using Ph.Rest;
using Umbraco.Cms.Core.Composing;

namespace Ph.Beamery.Api.Composers
{
    /// <summary>
    /// Register services with DI
    /// </summary>
    public class BeameryApiComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<BeameryConfig>(builder.Config.GetPhSection(BeameryConfig.ConfigSectionName));

            builder.Services.AddTransient<BeameryTokenService>();
            builder.Services.AddHttpClient<BeameryRestClient>()
               .SetHandlerLifetime(TimeSpan.FromMinutes(5))
               .AddPolicyHandler((f, _) =>
               {
                   var env = f.GetRequiredService<IWebHostEnvironment>();
                   return env.IsProduction() ? HttpPolicies.DefaultRetryPolicy() : HttpPolicies.DevelopmentRetryPolicy();
               })
               .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());


            builder.Services.AddScoped<IBeameryService, BeameryService>();
        }
    }
}
