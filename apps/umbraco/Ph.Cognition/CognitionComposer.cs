using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.Cognition.Captioning;
using Ph.Cognition.Services;
using Ph.Cognition.Translation;
using Ph.Cognition.Translation.Services;
using Polly;
using Polly.Extensions.Http;
using Polly.Retry;
using Umbraco.Cms.Core.Composing;

namespace Ph.Cognition
{
    /// <summary>
    /// Registers stuff for DI
    /// </summary>
    public sealed class CognitionComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Translation

            builder.Services.Configure<TranslationConfig>(builder.Config.GetPhSection(TranslationConfig.ConfigSectionName));

            builder.Services.AddSingleton<AzureTranslateRestService>();

            builder.Services.AddSingleton<ApiKeyTokenService>();

            builder.Services.AddSingleton<MicrosoftTranslationService>();

            builder.Services.AddHttpClient<AzureTranslateRestService>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler(RetryPolicy());

            // Captioning

            builder.Services.Configure<MediaCaptioningConfig>(builder.Config.GetPhSection(MediaCaptioningConfig.ConfigSectionName));

            // Umbraco

            builder.Services.AddSingleton<MediaClassifierService>();

            //builder.Services.AddHostedService<AltTextRecurringService>();
        }

        private static AsyncRetryPolicy<HttpResponseMessage> RetryPolicy()
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(0.5));
        }
    }
}
