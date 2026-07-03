using Ph.Rest;

namespace Ph.EasyApply.Api.Gem
{
    /// <summary>
    /// Configuration for the GEM API
    /// </summary>
    public sealed class GemConfig : IRestConfig
    {
        public const string ConfigSectionName = "Gem";

        public string ServiceName => "Gem";

        /// <summary>
        /// Gets the base API URL used for all requests
        /// </summary>
        public Uri ApiBaseUri => new("https://api.gem.com/v0/");

        /// <summary>
        /// The API key used to authenticate with the GEM API
        /// </summary>
        public required string ApiKey { get; set; }

        /// <summary>
        /// The API secret used to authenticate with the GEM API
        /// </summary>
        public required string ApiSecret { get; set; }

        /// <summary>
        /// The user ID used to create new candidates via API
        /// </summary>
        public string? ApiUserId { get; set; }

        /// <summary>
        /// The user email used to create new candidates via API
        /// </summary>
        public string? ApiUserEmail { get; set; }

        /// <summary>
        /// When true uses a mocked "fake" service
        /// </summary>
        public bool UseFakeService { get; set; }

        /// <summary>
        /// We consider the configuration to be valid if the API key and secret are set, and at least one of the user ID or email is set.
        /// Also if fake service is used, this is always true.
        /// </summary>
        /// <returns>True when configuration is valid or faked; otherwise false</returns>
        public bool IsConfigured() => this.UseFakeService || !string.IsNullOrEmpty(ApiKey) && !string.IsNullOrEmpty(ApiSecret) && (!string.IsNullOrEmpty(ApiUserId) || !string.IsNullOrEmpty(ApiUserEmail));
    }
}
