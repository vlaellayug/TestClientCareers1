using OpenAI.Chat;
using Ph.OpenAI.Models;

namespace Ph.OpenAI.Extensions
{
    public static class ChatCompletionExtensions
    {
        /// <summary>
        /// Converts a chat completion to a log entry that can be used to log to the database
        /// </summary>
        /// <param name="completion">The completion</param>
        /// <param name="userId">The Umbraco User ID of the person making the request</param>
        /// <returns>A log entry</returns>
        public static TokenLogEntry ToTokenLogEntry(this ChatCompletion completion, int userId)
        {
            TokenLogEntry entry = new()
            {
                CompletionTokens = completion.Usage.OutputTokenCount,
                Model = completion.Model,
                PromptTokens = completion.Usage.InputTokenCount,
                RequestId = completion.Id,
                TotalTokens = completion.Usage.TotalTokenCount,
                UserId = userId,
                RequestDate = completion.CreatedAt.UtcDateTime
            };

            return entry;
        }
    }
}
