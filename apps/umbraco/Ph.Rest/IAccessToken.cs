namespace Ph.Rest
{
    /// <summary>
    /// Represents an Access Token (eg. OAuth)
    /// </summary>
    public interface IAccessToken
    {
        /// <summary>
        /// Gets the token value
        /// </summary>
        string? Token { get; }

        /// <summary>
        /// Gets the date the token expires
        /// </summary>
        DateTimeOffset Expires { get; }

        /// <summary>
        /// Gets whether the token is currently valid
        /// </summary>
        bool IsValid { get; }
    }
}
