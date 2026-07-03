using Ph.OpenAI.Models;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Implementation of the token logging service that doesn't actually log anything (for when logging isn't enabled)
    /// </summary>
    public sealed class NullTokenLogService : ITokenLogService
    {
        /// <summary>
        /// Returns nothing nil nada
        /// </summary>
        public Task<List<TokenLogGroup>> GetMonthlyTokenSums()
        {
            return Task.FromResult(new List<TokenLogGroup>());
        }

        /// <summary>
        /// Does absolutely nothing :)
        /// </summary>
        public Task LogCompletionAsync(TokenLogEntry logEntry)
        {
            return Task.CompletedTask;
        }
    }
}
