using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;

namespace Ph.Auth.JumpCloud;

/// <summary>
/// Defines a set of options used by <see cref="JumpCloudAuthenticationHandler"/>.
/// </summary>
public class JumpCloudAuthenticationOptions : OAuthOptions
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JumpCloudAuthenticationOptions"/> class.
    /// </summary>
    public JumpCloudAuthenticationOptions()
    {
        ClaimsIssuer = JumpCloudAuthenticationDefaults.Issuer;
        CallbackPath = JumpCloudAuthenticationDefaults.CallbackPath;

        Scope.Add("openid");
        Scope.Add("profile");
        Scope.Add("email");

        ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
        ClaimActions.MapJsonKey(ClaimTypes.GivenName, "given_name");
        ClaimActions.MapJsonKey(ClaimTypes.Name, "name");
        ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "sub");
        ClaimActions.MapJsonKey(ClaimTypes.Surname, "family_name");
    }

    /// <summary>
    /// Gets or sets the JumpCloud custom authorization server to use for authentication.
    /// </summary>
    /// <remarks>
    /// The default value is <c>default</c>.
    /// </remarks>
    public string AuthorizationServer { get; set; } = JumpCloudAuthenticationDefaults.DefaultAuthorizationServer;

    /// <summary>
    /// Gets or sets the JumpCloud domain (Org URL) to use for authentication.
    /// </summary>
    public string? Domain { get; set; }

    /// <inheritdoc/>
    public override void Validate()
    {
        base.Validate();

        if (!Uri.TryCreate(AuthorizationEndpoint, UriKind.Absolute, out _))
        {
            throw new ArgumentException(
                $"The '{nameof(AuthorizationEndpoint)}' option must be set to a valid URI.",
                nameof(AuthorizationEndpoint));
        }

        if (!Uri.TryCreate(TokenEndpoint, UriKind.Absolute, out _))
        {
            throw new ArgumentException(
                $"The '{nameof(TokenEndpoint)}' option must be set to a valid URI.",
                nameof(TokenEndpoint));
        }

        if (!Uri.TryCreate(UserInformationEndpoint, UriKind.Absolute, out _))
        {
            throw new ArgumentException(
                $"The '{nameof(UserInformationEndpoint)}' option must be set to a valid URI.",
                nameof(UserInformationEndpoint));
        }
    }
}