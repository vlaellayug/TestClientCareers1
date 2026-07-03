using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Ph.ContentApi.Auth.Configuration;
using Ph.ContentApi.Auth.Internal;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Validates OIDC tokens against any external provider registered with member auth.
/// Looks up provider settings via <see cref="IMemberAuthProviderRegistry"/>, then
/// validates the token signature/issuer/audience against the provider's JWKS.
/// </summary>
internal sealed class OidcTokenValidator : IOidcTokenValidator
{
    private readonly IMemberAuthProviderRegistry registry;
    private readonly IHttpClientFactory httpClientFactory;
    private readonly IMemoryCache cache;
    private readonly ILogger<OidcTokenValidator> logger;

    public OidcTokenValidator(
        IMemberAuthProviderRegistry registry,
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        ILogger<OidcTokenValidator> logger)
    {
        this.registry = registry;
        this.httpClientFactory = httpClientFactory;
        this.cache = cache;
        this.logger = logger;
    }

    /// <inheritdoc />
    public async Task<OidcValidationResult> ValidateTokenAsync(string provider, string token)
    {
        var providerSettings = GetProviderSettings(provider);
        if (providerSettings is null || !providerSettings.Enabled)
        {
            return new OidcValidationResult(false, Error: $"Provider '{provider}' is not configured");
        }

        try
        {
            var signingKeys = await GetSigningKeysAsync(providerSettings.Authority!);

            var handler = new JwtSecurityTokenHandler();

            var validIssuers = new List<string> { providerSettings.Authority! };
            if (providerSettings.AdditionalValidIssuers?.Any() == true)
            {
                validIssuers.AddRange(providerSettings.AdditionalValidIssuers);
            }

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = validIssuers,
                ValidateAudience = true,
                ValidAudience = providerSettings.ClientId,
                ValidateLifetime = true,
                IssuerSigningKeys = signingKeys,
                ClockSkew = TimeSpan.FromMinutes(5)
            };

            var principal = handler.ValidateToken(token, validationParameters, out _);

            return new OidcValidationResult(
                IsValid: true,
                Email: GetEmailClaim(principal),
                Name: GetNameClaim(principal),
                Subject: GetSubjectClaim(principal),
                Groups: GetGroupClaims(principal));
        }
        catch (SecurityTokenExpiredException)
        {
            return new OidcValidationResult(false, Error: "Token has expired");
        }
        catch (SecurityTokenInvalidAudienceException)
        {
            return new OidcValidationResult(false, Error: "Invalid token audience");
        }
        catch (SecurityTokenInvalidIssuerException)
        {
            return new OidcValidationResult(false, Error: "Invalid token issuer");
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            return new OidcValidationResult(false, Error: "Invalid token signature");
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Failed to fetch OIDC discovery document for {Provider}", provider);
            return new OidcValidationResult(false, Error: "Unable to validate token: identity provider unreachable");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error validating OIDC token for {Provider}", provider);
            return new OidcValidationResult(false, Error: "Token validation failed");
        }
    }

    private OidcProviderSettings? GetProviderSettings(string provider)
    {
        if (string.IsNullOrEmpty(provider))
        {
            return null;
        }

        return registry.TryGet(provider, out var reg) ? reg.Settings : null;
    }

    private async Task<IEnumerable<SecurityKey>> GetSigningKeysAsync(string authority)
    {
        var cacheKey = $"oidc_keys_{authority}";
        if (cache.TryGetValue(cacheKey, out IEnumerable<SecurityKey>? keys) && keys is not null)
        {
            return keys;
        }

        var client = httpClientFactory.CreateClient();
        var discoveryUrl = $"{authority.TrimEnd('/')}/.well-known/openid-configuration";

        var discoveryDoc = await client.GetFromJsonAsync<JsonDocument>(discoveryUrl);
        var jwksUri = discoveryDoc!.RootElement.GetProperty("jwks_uri").GetString();

        var jwksResponse = await client.GetStringAsync(jwksUri);
        var jwks = new JsonWebKeySet(jwksResponse);
        keys = jwks.GetSigningKeys();

        cache.Set(cacheKey, keys, TimeSpan.FromHours(24));
        return keys;
    }

    private static string? GetEmailClaim(ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Email)?.Value
            ?? principal.FindFirst("email")?.Value
            ?? principal.FindFirst("preferred_username")?.Value;
    }

    private static string? GetNameClaim(ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Name)?.Value
            ?? principal.FindFirst("name")?.Value;
    }

    private static string? GetSubjectClaim(ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value
            ?? principal.FindFirst("oid")?.Value;
    }

    private static string[] GetGroupClaims(ClaimsPrincipal principal)
    {
        return principal.FindAll("groups")
            .Concat(principal.FindAll("roles"))
            .Select(c => c.Value)
            .ToArray();
    }
}
