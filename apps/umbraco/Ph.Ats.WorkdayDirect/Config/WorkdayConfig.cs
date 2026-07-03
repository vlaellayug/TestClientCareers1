namespace Ph.Ats.WorkdayDirect.Config
{
    public sealed class WorkdayConfig
    {
        public const string ConfigSectionName = "WorkdayDirect";

        public string ServiceName => "Workday";

        public required string DefaultLanguageCode { get; set; } = "en";

        /// <summary>
        /// The shared API Client credentials.
        /// </summary>
        public required WorkdayAuth Auth { get; set; }

        /// <summary>
        /// A dictionary of Workday refresh tokens, keyed by Language Code (e.g. "en_US", "es"). There should be at least one.
        /// </summary>
        public required Dictionary<string, string> RefreshTokens { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// API endpoint URLs
        /// </summary>
        public required WorkdayEndpoints Endpoints { get; set; }

        /// <summary>
        /// API content mapping configuration
        /// </summary>
        public required WorkdayMapping Mapping { get; set; } = new();

        /// <summary>
        /// Appplication form configuration
        /// </summary>
        public required WorkdayApply Apply { get; set; } = new();

        /// <summary>
        /// HTTP resilience and request throttling settings for Workday API traffic.
        /// </summary>
        public WorkdayResilience Resilience { get; set; } = new();

        /// <summary>
        /// Gets or sets optional lookup exclusions used to remove known-invalid Workday reference values.
        /// </summary>
        public WorkdayLookupFilters LookupFilters { get; set; } = new();

        /// <summary>
        /// The path to where the XML SOAP templates are stored
        /// </summary>
        public required string XmlTemplatesRootPath { get; set; } = "App_Plugins/Workday";

        /// <summary>
        /// Gets or sets the global Workday job posting site ID used when requesting job postings.
        /// This is the value sent as the Job_Posting_Site_ID in the SOAP request body.
        /// </summary>
        public required string JobPostingSiteId { get; set; } = "External";

        /// <summary>
        /// Retrieves the complete credentials for a specific language code.
        /// Implements fallback logic: Exact Match -> Parent Language -> Default.
        /// </summary>
        /// <param name="languageCode">The Umbraco language code (e.g. "en_US", "es", "fr_CA")</param>
        public WorkdayClientCredentials GetCredentialsFor(string? languageCode)
        {
            string refreshToken = GetRefreshTokenFor(languageCode);

            return new WorkdayClientCredentials(
                Auth.ClientId,
                Auth.ClientSecret,
                refreshToken,
                Auth.GrantType,
                Auth.TokenExpiryTime
            );
        }

        /// <summary>
        /// Gets the list of all language codes for which refresh tokens are configured. This can be used to determine which languages are supported by the Workday integration.
        /// </summary>
        /// <returns>A list of language codes</returns>
        public List<string> GetLanguages() => this.RefreshTokens.Keys.ToList();

        private string GetRefreshTokenFor(string? languageCode)
        {
            // 1. If no language provided, use default
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                return GetDefaultRefreshToken();
            }

            // 2. Try Exact Match (e.g. "en_US")
            if (RefreshTokens.TryGetValue(languageCode, out var exactMatch))
            {
                return exactMatch;
            }

            // 3. Try Parent Language (e.g. "en_US" -> "en")
            string twoLetterCode = GetTwoLetterISOLanguageName(languageCode);

            if (!string.IsNullOrEmpty(twoLetterCode) &&
                RefreshTokens.TryGetValue(twoLetterCode, out var parentMatch))
            {
                return parentMatch;
            }

            // 4. Fallback to Default
            return GetDefaultRefreshToken();
        }

        private string GetDefaultRefreshToken()
        {
            if (RefreshTokens.TryGetValue(DefaultLanguageCode, out var defaultToken))
            {
                return defaultToken;
            }

            // Safety check: if configuration is broken and default key is missing
            throw new KeyNotFoundException($"The DefaultLanguageCode '{DefaultLanguageCode}' was not found in the RefreshTokens configuration.");
        }

        private static string GetTwoLetterISOLanguageName(string name)
        {
            if (name.Length < 2) return name;

            var separators = new[] { '_', '-' };
            var parts = name.Split(separators);

            return parts.Length > 0 ? parts[0] : name;
        }
    }
}
