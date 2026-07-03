using Ph.OpenAI.Models;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Represents a service for logging token usage for OpenAI services
    /// </summary>
    public interface ITokenLogService
    {
        Task LogCompletionAsync(TokenLogEntry logEntry);

        Task<List<TokenLogGroup>> GetMonthlyTokenSums();
    }
}