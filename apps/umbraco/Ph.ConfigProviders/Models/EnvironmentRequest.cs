namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Used to pass environment key
    /// </summary>
    public class EnvironmentRequest
    {
        /// <summary>
        /// Get or set the encryption key passed from the client
        /// </summary>
        public string? PassedKey { get; set; }
    }
}
