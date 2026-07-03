using System.Diagnostics.CodeAnalysis;

namespace Ph.Rest
{
    /// <summary>
    /// Represents a simple API key token
    /// </summary>
    public sealed class ApiKeyToken : IAccessToken
    {
        public ApiKeyToken()
        {
        }

        /// <summary>
        /// Instantiates with the API key
        /// </summary>
        /// <param name="key">The API key</param>
        public ApiKeyToken(string key)
        {
            this.Token = key;
        }

        /// <summary>
        /// Gets the API key
        /// </summary>
        public string? Token {  get; set; }

        /// <summary>
        /// Gets the expiry date, which is by default never
        /// </summary>
        public DateTimeOffset Expires { get; set; } = DateTimeOffset.MaxValue;

        /// <summary>
        /// Gets whether the token is set and valid
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Token))]
        public bool IsValid => !string.IsNullOrEmpty(Token);
    }
}
