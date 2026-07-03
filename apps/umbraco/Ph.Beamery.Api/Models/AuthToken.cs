using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Ph.Rest;

namespace Ph.Beamery.Api.Models
{
    /// <summary>
    /// Represents an authentication token required for API requests
    /// </summary>
    public class BeameryAuthToken : IAccessToken
    {
        /// <summary>
        /// Gets the actual token, if set
        /// </summary>
        [JsonPropertyName("token")]
        public string? Token { get; internal set; }

        /// <summary>
        /// Gets the date/time the token was created
        /// </summary>
        public DateTimeOffset DateCreated { get; internal set; }

        /// <summary>
        /// Gets the time the token expires
        /// </summary>
        public DateTimeOffset Expires { get; internal set; }

        /// <summary>
        /// Gets whether a token has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Token))]
        public bool HasToken => !string.IsNullOrEmpty(this.Token);

        /// <summary>
        /// Gets whether the token has a valid response status code
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Token))]
        public bool IsValid => this.HasToken && this.StatusCode == 200;

        /// <summary>
        /// Gets any optional additional message
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets the HTTP status code when requested
        /// </summary>
        public int StatusCode { get; internal set; }

        public override string ToString() => $"Token: {this.Token} Expires: {this.Expires}";
    }
}
