using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Cognition.Translation
{
    /// <summary>
    /// Gets the translator configuration
    /// </summary>
    /// <remarks>
    /// See https://portal.azure.com/#@phcdevoutlook.onmicrosoft.com/resource/subscriptions/68f515a9-303d-49a7-8c5c-181d053bec7e/resourceGroups/PhCreative-Internal/providers/Microsoft.CognitiveServices/accounts/ph-translate-global/cskeys
    /// </remarks>
    public sealed class TranslationConfig : IRestConfig
    {
        public const string ConfigSectionName = "Translator";

        /// <summary>
        /// Gets the API version
        /// </summary>
        public string ApiVersion => "3.0";

        /// <summary>
        /// Gets the service name
        /// </summary>
        public string ServiceName => "MS Text Translator";

        /// <summary>
        /// Gets the API key
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets the base API endpoint
        /// </summary>
        public Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Checks whether it is configured
        /// </summary>
        /// <returns>True if configured; otherwise false</returns>
        public bool IsConfigured() => !ApiBaseUri.IsEmpty() && !string.IsNullOrEmpty(ApiKey) && !string.IsNullOrEmpty(ApiVersion);
    }
}
