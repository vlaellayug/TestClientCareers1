using Microsoft.Extensions.Options;
using OpenAI.Chat;
using Ph.OpenAI;

namespace Ph.EasyApply.CvParsing.OpenAI
{
    /// <summary>
    /// Creates and configures the OpenAI chat client used for CV parsing.
    /// </summary>
    internal sealed class OpenAICvClientFactory
    {
        public OpenAICvClientFactory(IOptions<OpenAIConfig> config)
        {
            Config = config.Value;
            ChatClient = new ChatClient(config.Value.NanoModel, config.Value.ApiKey);
        }

        public OpenAIConfig Config { get; }

        public ChatClient ChatClient { get; }
    }
}
