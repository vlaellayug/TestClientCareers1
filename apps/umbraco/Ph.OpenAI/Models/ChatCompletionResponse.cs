using System.Diagnostics.CodeAnalysis;
using OpenAI.Chat;

namespace Ph.OpenAI.Models
{
    /// <summary>
    /// Represents the response
    /// </summary>
    public class ChatCompletionResponse
    {
        public ChatCompletion? ChatCompletion { get; set; }


        [MemberNotNullWhen(returnValue: true, nameof(ChatCompletion))]
        public bool Success { get; set; }
    }
}
