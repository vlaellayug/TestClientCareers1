using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Ph.BasePackage.Configuration;
using Ph.Modules.HeadlessPreview.Models;

namespace Ph.Modules.HeadlessPreview.Services
{
    /// <summary>
    /// Parses template URLs by replacing placeholders with actual values and generating JWT tokens.
    ///
    /// Supported placeholders:
    /// - {hostname}: The language/culture prefix from Umbraco domain configuration (e.g., "/en", "/uk")
    /// - {slug}: The URL path/slug for the content
    /// - {token}: A JWT token for secure preview authentication
    ///
    /// Example template: "https://example.com/{hostname}{slug}/preview?token={token}"
    /// </summary>
    public class TemplateUrlParser : ITemplateUrlParser
    {
        /// <summary>
        /// JWT token expiry time in minutes. Tokens are short-lived for security.
        /// </summary>
        private const int TOKEN_EXPIRY_MINUTES = 15;

        /// <summary>
        /// Minimum required length for the JWT secret key (256 bits = 32 bytes).
        /// </summary>
        private const int MIN_SECRET_KEY_BYTES = 32;

        private readonly IOptions<FrontendConfig> frontendConfig;
        private readonly ILogger<TemplateUrlParser> logger;

        public TemplateUrlParser(
            IOptions<FrontendConfig> frontendConfig,
            ILogger<TemplateUrlParser> logger)
        {
            this.frontendConfig = frontendConfig ?? throw new ArgumentNullException(nameof(frontendConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public string Parse(string templateUrl, string hostname, string slug)
        {
            var replacements = new Dictionary<string, string>
            {
                { $"{{{TemplateUrlPlaceHolder.Hostname.ToString().ToLower()}}}", hostname.Trim('/') },
                { $"{{{TemplateUrlPlaceHolder.Slug.ToString().ToLower()}}}", !string.IsNullOrEmpty(slug) ? slug.EnsureStartsWith("/") : "" },
                { $"{{{TemplateUrlPlaceHolder.Token.ToString().ToLower()}}}", GenerateJwtToken() }
            };

            return templateUrl.ReplaceMany(replacements);
        }

        /// <inheritdoc />
        public TemplateUrlPlaceHolder[] GetPlaceHolders(string templateUrl)
        {
            var placeHolders = new List<TemplateUrlPlaceHolder>();
            foreach (TemplateUrlPlaceHolder placeHolder in Enum.GetValues(typeof(TemplateUrlPlaceHolder)))
            {
                if (templateUrl.Contains($"{{{placeHolder}}}", StringComparison.InvariantCultureIgnoreCase))
                    placeHolders.Add(placeHolder);
            }

            return placeHolders.ToArray();
        }

        /// <summary>
        /// Generates a short-lived JWT token for preview authentication.
        /// The token includes a "purpose" claim set to "preview" and an "iat" (issued at) timestamp.
        /// </summary>
        /// <returns>The JWT token string, or empty string if the secret key is not configured.</returns>
        private string GenerateJwtToken()
        {
            var keyString = frontendConfig.Value.PreviewSecretKey;

            if (string.IsNullOrEmpty(keyString))
            {
                logger.LogWarning("PreviewSecretKey is not configured. JWT token will not be generated.");
                return string.Empty;
            }

            var keyBytes = Encoding.UTF8.GetBytes(keyString);
            if (keyBytes.Length < MIN_SECRET_KEY_BYTES)
            {
                logger.LogWarning(
                    "PreviewSecretKey is too short ({ActualLength} bytes). Minimum required is {MinLength} bytes. JWT token will not be generated.",
                    keyBytes.Length,
                    MIN_SECRET_KEY_BYTES);
                return string.Empty;
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("purpose", "preview"),
                    new Claim("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
                }),
                Expires = DateTime.UtcNow.AddMinutes(TOKEN_EXPIRY_MINUTES),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(keyBytes),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
