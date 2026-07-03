namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Used to return a response message back
    /// </summary>
    public sealed class UpdateResponse
    {
        /// <summary>
        /// Gets whether the operation was a success
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets any message
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }
}
