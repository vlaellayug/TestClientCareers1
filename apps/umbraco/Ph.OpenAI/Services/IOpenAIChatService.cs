using OpenAI.Chat;
using Ph.OpenAI.Models;

namespace Ph.OpenAI.Services
{
    public interface IOpenAIChatService
    {
        Task<ChatCompletionResponse> ChatCompletionAsync(IEnumerable<ChatMessage> messages, ChatCompletionOptions? options = null, int userId = -1, CancellationToken cancellationToken = default);

        Task<ChatCompletionResponse> ChatCompletionAsync(IEnumerable<ChatMessage> messages, int maxTokens, float? temperature = null, int userId = -1, CancellationToken cancellationToken = default);

        Task<ChatCompletionResponse> ChatCompletionWithModelAsync(IEnumerable<ChatMessage> messages, string model, ChatCompletionOptions? options = null, int userId = -1, CancellationToken cancellationToken = default);

        Task<ChatCompletionResponse> ChatCompletionWithModelAsync(IEnumerable<ChatMessage> messages, string model, int maxTokens, float? temperature = null, int userId = -1, CancellationToken cancellationToken = default);
    }
}