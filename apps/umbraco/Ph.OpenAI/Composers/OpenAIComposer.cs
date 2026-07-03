using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.OpenAI.Services;
using Umbraco.Cms.Core.Composing;

namespace Ph.OpenAI.Composers
{
    /// <summary>
    /// Registers stuff for DI for OpenAI services and config
    /// </summary>
    public sealed class OpenAIComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var settings = builder.Config.GetPhSection(FeaturesConfig.ConfigSectionName);

            builder.Services.Configure<OpenAIConfig>(builder.Config.GetPhSection(OpenAIConfig.ConfigSectionName));

            builder.Services.AddSingleton<OpenAIChatClientFactory>();

            builder.Services.AddSingleton<IOpenAIChatService, OpenAIChatService>();
            builder.Services.AddSingleton<IOpenAIImageCaptionService, OpenAIImageCaptionService>();

            var config = settings.Get<FeaturesConfig>();

            if (config != null && config.OpenAI.LogTokenUsage)
            {
                builder.Services.AddSingleton<ITokenLogService, DatabaseTokenLogService>();
            }
            else
            {
                builder.Services.AddSingleton<ITokenLogService, NullTokenLogService>();
            }
        }
    }
}