namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Shared Workday API client authentication configuration.
    /// </summary>
    public sealed class WorkdayAuth
    {
        /// <summary>
        /// Gets or sets the unique identifier for the client which is mapped to Username
        /// </summary>
        public required string ClientId { get; set; }

        /// <summary>
        /// Gets or sets the client secret used for authentication which is mapped to Password
        /// </summary>
        public required string ClientSecret { get; set; }

        /// <summary>
        /// Gets or sets the grant type used for authentication or token requests - this should be set to "refresh_token"
        /// </summary>
        public string GrantType { get; set; } = "refresh_token";

        /// <summary>
        /// Gets the time span for which the token is valid. This is used to determine when to refresh the token as Workday does not provide an expiry time in the response.
        /// </summary>
        public TimeSpan TokenExpiryTime { get; set; } = TimeSpan.FromMinutes(30);

        /// <summary>
        /// Gets the name of the HTTP client used for authentication
        /// </summary>
        public const string HttpClientName = "workday-auth";
    }

    /// <summary>
    /// Represents the resolved credentials for a specific language request.
    /// </summary>
    public record WorkdayClientCredentials(
        string ClientId,
        string ClientSecret,
        string RefreshToken,
        string GrantType,
        TimeSpan TokenExpiryTime);
}