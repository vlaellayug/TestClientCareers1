using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.BackOffice.Security;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.Modules.Portal
{
    [Route("/portal-login")]
    public class PortalLoginController : UmbracoApiController
    {
        private readonly IUserService userService;
        private readonly IBackOfficeSignInManager signInManager;
        private readonly IBackOfficeUserManager userManager;
        private readonly IOptions<PortalConfig> portalConfig;
        private readonly GlobalSettings globalSettings;
        private readonly ILogger<PortalLoginController> logger;

        public PortalLoginController(IUserService userService, IBackOfficeSignInManager signInManager, IBackOfficeUserManager userManager, IOptions<PortalConfig> portalConfig, IOptions<GlobalSettings> globalSettings, ILogger<PortalLoginController> logger)
        {
            this.userService = userService ?? throw new ArgumentNullException(nameof(userService));
            this.signInManager = signInManager ?? throw new ArgumentNullException(nameof(signInManager));
            this.userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
            this.portalConfig = portalConfig ?? throw new ArgumentNullException(nameof(portalConfig));
            this.globalSettings = globalSettings?.Value ?? throw new ArgumentNullException(nameof(globalSettings));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpGet]
        public async Task<IActionResult> Login([FromQuery] string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return Unauthorized("Missing token.");

            var secret = portalConfig.Value.Secret;

            if (string.IsNullOrWhiteSpace(secret))
                return Unauthorized("Server is not configured with secret.");

            ClaimsPrincipal principal;
            try
            {
                var handler = new JwtSecurityTokenHandler();

                var jsonToken = handler.ReadJwtToken(token);

                var validationParameters = new TokenValidationParameters
                {
                    ValidAudience = "umbraco-cms",
                    ValidateAudience = true,
                    ValidateIssuer = false,
                    ValidateLifetime = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                principal = handler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Token validation failed: {Message}", ex.Message);
                return Unauthorized("Invalid token: " + ex.Message);
            }

            var email = principal.FindFirstValue("email") ?? principal.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress") ?? principal.FindFirstValue(ClaimTypes.Email);

            if (string.IsNullOrWhiteSpace(email))
            {
                var availableClaims = string.Join(", ", principal.Claims.Select(c => $"'{c.Type}': '{c.Value}'"));
                return Unauthorized($"JWT does not contain an email claim. Available claims: {availableClaims}");
            }

            // Get or create Umbraco user
            IUser? user = userService.GetByEmail(email);
            if (user == null)
            {
                logger.LogInformation("Creating new user for email: {Email}", email);
                user = userService.CreateUserWithIdentity(email, email);

                var editorGroup = userService.GetUserGroupByAlias(Constants.Security.EditorGroupAlias);

                if (editorGroup != null)
                {
                    user.AddGroup((IReadOnlyUserGroup)editorGroup);
                }

                userService.Save(user);
            }
            else
            {
                logger.LogInformation("Found existing user with key: {Key} for email: {Email}", user.Key, email);
            }

            // Create BackOffice Identity User - only needed for authentication
            var existingBackOfficeUser = await userManager.FindByIdAsync(user.Key.ToString());
            if (existingBackOfficeUser == null)
            {
                var backOfficeUser = BackOfficeIdentityUser.CreateNew(globalSettings, user.Key.ToString(), user.Username, user.Email, null);

                var createResult = await userManager.CreateAsync(backOfficeUser);

                if (!createResult.Succeeded)
                {
                    logger.LogError("Failed to create back office user: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
                    return StatusCode(500, "Failed to create back office user");
                }

                existingBackOfficeUser = backOfficeUser;
            }

            // Sign in using the proper Umbraco back office authentication
            await signInManager.SignInAsync(existingBackOfficeUser, isPersistent: true);

            // Return HTML with JavaScript redirect to ensure proper cookie handling
            return Content($@"
                <!DOCTYPE html>
                <html>
                <head>
                    <title>Signing into Umbraco...</title>
                    <style>
                        body {{ font-family: Arial, sans-serif; text-align: center; padding: 50px; }}
                        .loading {{ font-size: 18px; margin: 20px 0; }}
                    </style>
                </head>
                <body>
                    <h2>Authentication Successful</h2>
                    <div class='loading'>Redirecting to Umbraco back office...</div>
                    <script>
                        console.log('Authentication completed, redirecting to Umbraco...');
                        // Wait a moment for cookies to be properly set
                        setTimeout(function() {{
                            window.location.href = '/umbraco#/dashboard';
                        }}, 1500);
                    </script>
                </body>
                </html>
            ", "text/html");
        }
    }
}
