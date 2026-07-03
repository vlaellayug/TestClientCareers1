using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using Ph.OpenAI.Extensions;
using Ph.OpenAI.Models;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Service for making requests to OpenAI
    /// </summary>
    public sealed class OpenAIChatService : IOpenAIChatService
    {
        private readonly OpenAIChatClientFactory chatClientFactory;
        private readonly ITokenLogService tokenLogService;
        private readonly IOptions<OpenAIConfig> config;
        private readonly ILogger<OpenAIChatService> logger;

        public OpenAIChatService(OpenAIChatClientFactory chatClientFactory, ITokenLogService tokenLogService, IOptions<OpenAIConfig> configOptions, ILogger<OpenAIChatService> logger)
        {
            this.chatClientFactory = chatClientFactory;
            this.tokenLogService = tokenLogService ?? throw new ArgumentNullException(nameof(tokenLogService));
            this.config = configOptions ?? throw new ArgumentNullException(nameof(configOptions));
            this.logger = logger;
        }

        public Task<ChatCompletionResponse> ChatCompletionAsync(IEnumerable<ChatMessage> messages, ChatCompletionOptions? options = null, int userId = -1, CancellationToken cancellationToken = default)
        {
            return ChatCompletionWithModelAsync(messages, config.Value.DefaultModel, options, userId, cancellationToken);
        }

        public Task<ChatCompletionResponse> ChatCompletionAsync(IEnumerable<ChatMessage> messages, int maxTokens, float? temperature = null, int userId = -1, CancellationToken cancellationToken = default)
        {
            return ChatCompletionWithModelAsync(messages, config.Value.DefaultModel, maxTokens, temperature, userId, cancellationToken);
        }

        public Task<ChatCompletionResponse> ChatCompletionWithModelAsync(IEnumerable<ChatMessage> messages, string model, int maxTokens, float? temperature = null, int userId = -1, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(messages);

            var options = new ChatCompletionOptions
            {
                MaxOutputTokenCount = maxTokens
            };

            options.Temperature = temperature ?? options.Temperature;

            return ChatCompletionWithModelAsync(messages, model, options, userId, cancellationToken);
        }

        public async Task<ChatCompletionResponse> ChatCompletionWithModelAsync(IEnumerable<ChatMessage> messages, string model, ChatCompletionOptions? options = null, int userId = -1, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(messages);
            ChatCompletionResponse response = new();

            options ??= new ChatCompletionOptions { MaxOutputTokenCount = config.Value.TokenLimits.MediumTokenLimit };

            try
            {
                var client = this.chatClientFactory.GetChatClient(model);
                var completion = await client.CompleteChatAsync(messages, options, cancellationToken);

                if (completion.Value != null && completion.Value.Content.Count > 0)
                {
                    response.ChatCompletion = completion.Value;
                    response.Success = true;
                    await tokenLogService.LogCompletionAsync(completion.Value.ToTokenLogEntry(userId));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "OpenAI error using model {Model}: {Message}", model, ex.Message);
            }

            return response;
        }
    }
}