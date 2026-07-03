using Ph.BasePackage.DataAnnotations;
using Ph.BasePackage.Helpers;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Config
{
    /// <summary>
    /// SuccessFactors API config
    /// </summary>
    public sealed class SuccessFactorsConfig : IRestConfig
    {
        /// <summary>
        /// Gets the section name in appSettings
        /// </summary>
        public const string ConfigSectionName = "SuccessFactors";

        /// <summary>
        /// Gets the friendly name of the service (for logging etc.)
        /// </summary>
        public string ServiceName => "SuccessFactors";

        /// <summary>
        /// Gets the base URL for requests to the API
        /// </summary>
        [NotEmptyUri]
        public required Uri ApiBaseUri { get; set; } = UriHelper.EmptyUri;

        /// <summary>
        /// Get or sets the requested authentication type
        /// </summary>
        public SapAuthType AuthType { get; set; } = SapAuthType.NotSet;

        /// <summary>
        /// API Key authentication settings
        /// </summary>
        public ApiKeyAuth ApiKeyAuth { get; set; } = new ApiKeyAuth();

        /// <summary>
        /// OAuth authentication settings
        /// </summary>
        public OAuth OAuth { get; set; } = new OAuth();

        /// <summary>
        /// OpenID Connect authentication settings
        /// </summary>
        public OIDCAuth OIDCAuth { get; set; } = new OIDCAuth();

        /// <summary>
        /// Basic authentication settings
        /// </summary>
        public BasicAuth BasicAuth { get; set; } = new BasicAuth();

        /// <summary>
        /// OData filter used to limit the results
        /// </summary>
        public string? Filter { get; set; }

        /// <summary>
        /// OData fields to select
        /// </summary>
        public string? Select { get; set; }

        /// <summary>
        /// OData expand used to include related entities
        /// </summary>
        public string? Expand { get; set;  }

        /// <summary>
        /// When true (default), the bulk job-list pipeline drops requisitions that do not
        /// have at least one currently-active external posting (board id "_external",
        /// postingStatus in 1/2/6 Posted/Updated/Reposted, postEndDate null or future).
        /// The requisition's own <c>internalStatus</c> + <c>status</c> values only reflect
        /// administrative state, not posting state, so without this gate the search index
        /// can contain jobs that reject applications with COE0019. Disable only if the
        /// tenant cannot return <c>jobReqPostings</c> via $expand (rare).
        /// </summary>
        public bool RequireActiveExternalPosting { get; set; } = true;

        /// <summary>
        /// Gets any default settings for SuccessFactors entities
        /// </summary>
        public Defaults Defaults { get; set; } = new Defaults();
    }

    /// <summary>
    /// API Key authentication settings
    /// </summary>
    public sealed class ApiKeyAuth
    {
        /// <summary>
        /// Gets the API key if using API key authentication
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// OAuth authentication settings
    /// </summary>
    public sealed class OAuth
    {
        /// <summary>
        /// Gets the company ID when using OAuth
        /// </summary>
        public string CompanyId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the client ID when using OAuth
        /// </summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the SAML assertion when using OAuth
        /// </summary>
        public string SamlAssertion { get; set; } = string.Empty;

        /// <summary>
        /// Gets the path to the PEM file containing the certificate and encrypted private key used to sign the SAML assertion.
        /// This can EITHER be the absolute path OR relative to the web root
        /// </summary>
        public string CertificatePemPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets the database file setting key containing the PEM certificate and encrypted private key.
        /// When set, this is preferred over <see cref="CertificatePemPath"/>.
        /// </summary>
        public string CertificatePemSettingKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets the password used to decrypt the private key in the PEM file.
        /// </summary>
        public string CertificatePassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets the issuer value for generated SAML assertions.
        /// </summary>
        public string AssertionIssuer { get; set; } = string.Empty;

        /// <summary>
        /// Gets the NameID value (usually the asserted SuccessFactors API user) for generated SAML assertions.
        /// </summary>
        public string AssertionSubjectNameId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the audience value for generated SAML assertions.
        /// </summary>
        public string AssertionAudience { get; set; } = string.Empty;

        /// <summary>
        /// Gets the recipient value for generated SAML assertions. Defaults to the token endpoint when left empty.
        /// </summary>
        public string AssertionRecipient { get; set; } = string.Empty;

        /// <summary>
        /// Gets the NameID format for generated SAML assertions.
        /// </summary>
        public string AssertionNameIdFormat { get; set; } = "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified";

        /// <summary>
        /// Gets how many minutes generated assertions remain valid for.
        /// </summary>
        public int AssertionLifetimeMinutes { get; set; } = 5;

        /// <summary>
        /// Gets the clock-skew tolerance in minutes for generated assertions.
        /// </summary>
        public int AssertionClockSkewMinutes { get; set; } = 1;

        /// <summary>
        /// Gets the full OAuth token URI. If set, this is used instead of combining <see cref="TokenPath"/> with <see cref="SuccessFactorsConfig.ApiBaseUri"/>.
        /// </summary>
        public string TokenUri { get; set; } = string.Empty;

        /// <summary>
        /// Gets the OAuth grant type
        /// </summary>
        public string GrantType { get; set; } = "urn:ietf:params:oauth:grant-type:saml2-bearer";

        /// <summary>
        /// Gets the OAuth token path relative to the <see cref="ApiBaseUri"/>
        /// </summary>
        public string TokenPath { get; set; } = "/oauth/token";

        /* SMART RESOLVERS */

        /// <summary>
        /// Derives the Token URI from the ApiBaseUri domain + TokenPath, unless explicitly overridden.
        /// </summary>
        public Uri GetResolvedTokenUri(Uri apiBaseUri)
        {
            if (!string.IsNullOrWhiteSpace(TokenUri))
                return new Uri(TokenUri, UriKind.Absolute);

            // Extracts "https://apisalesdemo8.successfactors.com" and appends "/oauth/token"
            var baseDomain = apiBaseUri.GetLeftPart(UriPartial.Authority);
            return new Uri($"{baseDomain}/{TokenPath.TrimStart('/')}");
        }

        /// <summary>
        /// Derives the Assertion Recipient from the resolved Token URI, unless explicitly overridden.
        /// </summary>
        public string GetResolvedAssertionRecipient(Uri apiBaseUri)
        {
            if (!string.IsNullOrWhiteSpace(AssertionRecipient))
                return AssertionRecipient;

            return GetResolvedTokenUri(apiBaseUri).ToString();
        }
    }

    /// <summary>
    /// OpenID Connect authentication settings
    /// </summary>
    public sealed class OIDCAuth
    {
        /// <summary>
        /// Gets the client ID when using OIDC
        /// </summary>
        public string ClientId { get; set; } = string.Empty;
        /// <summary>
        /// Gets the client secret when using OIDC
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;
        /// <summary>
        /// Gets the OIDC token path relative to the <see cref="ApiBaseUri"/>
        /// </summary>
        public string TokenPath { get; set; } = "/oauth/token";
    }

    /// <summary>
    /// Basic authentication settings
    /// </summary>
    public sealed class BasicAuth
    {
        /// <summary>
        /// Gets the basic auth username
        /// </summary>
        public string Username { get; set; } = string.Empty;
        /// <summary>
        /// Gets the basic auth password
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Default settings for SuccessFactors entities
    /// </summary>
    public sealed class Defaults
    {
        /// <summary>
        /// Gets the default locale to request from SAP when the incoming request supplies no usable
        /// language (e.g. a missing or blank Accept-Language header). Expressed in either hyphenated
        /// (en-GB) or underscored (en_GB) form; it is normalised to SAP's underscored form before use.
        /// This is the per-instance UI fallback and is distinct from SuccessFactors' own en_US
        /// last-resort label resolution. Defaults to SuccessFactors' standard en_US; UK instances
        /// such as Warburtons override this to en_GB in appsettings.
        /// </summary>
        public string DefaultLocale { get; set; } = "en_US";

        /// <summary>
        /// Gets whether candidate tags should be sent when creating new candidates.
        /// Disable this for tenants where Recruiting Candidate Tagging is not enabled.
        /// </summary>
        public bool CandidateTaggingEnabled { get; set; } = true;

        /// <summary>
        /// Gets the default candidate tag to apply to new candidates
        /// </summary>
        public string? CandidateTag { get; set; } = "Happydance";

        /// <summary>
        /// Gets the default partner source to apply to new candidates. 
        /// This is an integer expressed as a string and default is "0" if not set
        /// </summary>
        public string? PartnerSource { get; set; }

        /// <summary>
        /// Gets the default application source to apply to new job applications
        /// </summary>
        public string? ApplicationSource { get; set; }

        /// <summary>
        /// Gets the default candidate source ID (this will be an integer set in SF) to apply to new job applications, if not set on the application.
        /// </summary>
        public int? CandidateSourceId { get; set; }
    }
}
