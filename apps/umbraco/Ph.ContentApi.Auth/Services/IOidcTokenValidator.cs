namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Service for validating OIDC tokens from external identity providers.
/// </summary>
public interface IOidcTokenValidator
{
    /// <summary>
    /// Validate an OIDC token from the specified provider.
    /// </summary>
    Task<OidcValidationResult> ValidateTokenAsync(string provider, string token);
}

/// <summary>
/// Result of OIDC token validation.
/// </summary>
public record OidcValidationResult(
    bool IsValid,
    string? Error = null,
    string? Email = null,
    string? Name = null,
    string? Subject = null,
    string[]? Groups = null);
