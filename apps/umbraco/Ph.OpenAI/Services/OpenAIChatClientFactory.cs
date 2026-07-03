using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace Ph.OpenAI.Services
{
    public sealed class OpenAIChatClientFactory
    {
        private readonly OpenAIConfig _config;
        private readonly ConcurrentDictionary<string, ChatClient> _clients = new();

        public OpenAIChatClientFactory(IOptions<OpenAIConfig> config)
        {
            _config = config.Value;
            // Pre-warm the default client to maintain current behavior
            GetChatClient(_config.DefaultModel);
        }

        // Backward compatibility: Returns the default client
        public ChatClient ChatClient => GetChatClient(_config.DefaultModel);

        // New method: Returns a specific client by model name
        public ChatClient GetChatClient(string? model = null)
        {
            var modelName = model ?? _config.DefaultModel;
            return _clients.GetOrAdd(modelName, m => new ChatClient(m, _config.ApiKey));
        }
    }
}