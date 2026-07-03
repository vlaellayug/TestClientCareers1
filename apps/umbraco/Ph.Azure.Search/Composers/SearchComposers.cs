using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Extensions;
using Ph.Rest;
using Polly;
using Umbraco.Cms.Core.Composing;

namespace Ph.Azure.Search.Composers
{
    /// <summary>
    /// Registers services with DI - see https://docs.umbraco.com/umbraco-cms/reference/using-ioc
    /// </summary>
    public sealed class SearchComposers : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<AzureSearchConfig>(builder.Config.GetPhSection(AzureSearchConfig.ConfigSectionName));
            builder.Services.AddOptions<AzureSearchConfig>().ValidateDataAnnotations().ValidateOnStart();

            builder.Services.Configure<MultilingualSearchOptions>(builder.Config.GetPhSection(MultilingualSearchOptions.ConfigSectionName));

            builder.Services.AddHttpClient<AzureSearchRestService>()
            .AddPolicyHandler((f, _) =>
            {
                var env = f.GetRequiredService<IWebHostEnvironment>();
                return env.IsProduction() ? HttpPolicies.RetryPolicy(
                [
                    TimeSpan.FromMinutes(1)
                ]) 
                : HttpPolicies.DevelopmentRetryPolicy();
            })
            .AddTransientHttpErrorPolicy(builder => builder.CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 2,
                durationOfBreak: TimeSpan.FromMinutes(5)
            ))
            .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());

            builder.Services.AddSingleton<ISearchClientFactory, DefaultSearchClientFactory>();

            builder.Services.AddTransient<ISearchFilterBuilder, SearchFilterBuilder>();

            builder.Services.AddSingleton<SearchStateService>();
            builder.Services.AddSingleton<AzureSearchResilienceService>();
        }
    }
}
