using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ph.Auth.Configuration;
using Ph.Auth.Internal;

namespace Ph.Auth.Providers.Okta
{
    public static class OktaSsoExtensions
    {
        internal const string BackOfficeSchemeName = "OktaUsers";

        /// <summary>
        /// Registers Okta SSO for the Umbraco back office. Reads <c>ClientSSO:Okta</c>.
        /// </summary>
        public static IUmbracoBuilder AddOktaBackOfficeSso(this IUmbracoBuilder builder, IConfiguration configuration)
        {
            return SsoRegistrar.RegisterBackOfficeProvider(
                builder,
                configuration,
                BackOfficeSchemeName,
                SsoConfigurationKeys.Okta,
                static (authBuilder, scheme, displayName, config) =>
                {
                    authBuilder.AddOkta(scheme, displayName, options =>
                    {
                        config.GetSection(SsoConfigurationKeys.Okta + SsoConfigurationKeys.CredentialsSuffix).Bind(options);
                        ConfigureRemoteAuthHardening(options, scheme, "/umbraco/login");
                    });
                });
        }

        private static void ConfigureRemoteAuthHardening(OAuthOptions options, string scheme, string failureRedirectPath)
        {
            options.CorrelationCookie.SameSite = SameSiteMode.None;
            options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;

            options.Events ??= new OAuthEvents();
            options.Events.OnRedirectToAuthorizationEndpoint = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Ph.Auth.Providers.Okta");

                var redirectUri = new Uri(context.RedirectUri);
                var hasState = global::Microsoft.AspNetCore.WebUtilities.QueryHelpers
                    .ParseQuery(redirectUri.Query)
                    .ContainsKey("state");

                logger.LogInformation(
                    "Starting Okta remote authentication for scheme {Scheme}. CallbackPath={CallbackPath}, redirectHost={RedirectHost}, redirectPath={RedirectPath}, hasState={HasState}.",
                    scheme,
                    options.CallbackPath.Value,
                    redirectUri.Host,
                    redirectUri.AbsolutePath,
                    hasState);

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };

            options.Events.OnCreatingTicket = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Ph.Auth.Providers.Okta");

                var claimTypes = context.Principal?.Claims
                    .Select(claim => claim.Type)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(type => type, StringComparer.Ordinal)
                    .Take(25)
                    .ToArray() ?? [];

                logger.LogInformation(
                    "Okta remote authentication ticket created for scheme {Scheme}. HasPrincipal={HasPrincipal}, isAuthenticated={IsAuthenticated}, claimCount={ClaimCount}, hasEmailClaim={HasEmailClaim}, claimTypes={ClaimTypes}.",
                    scheme,
                    context.Principal is not null,
                    context.Principal?.Identity?.IsAuthenticated,
                    context.Principal?.Claims.Count() ?? 0,
                    context.Principal?.Claims.Any(claim => IsEmailClaim(claim.Type)) ?? false,
                    claimTypes);

                return Task.CompletedTask;
            };

            options.Events.OnRemoteFailure = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Ph.Auth.Providers.Okta");

                var request = context.Request;
                var hasCorrelationCookie = request.Cookies.Keys.Any(
                    key => key.Contains(".AspNetCore.Correlation.", StringComparison.Ordinal)
                        && key.Contains(scheme, StringComparison.Ordinal));

                logger.LogWarning(
                    context.Failure,
                    "Okta remote authentication failed for scheme {Scheme}. Path={Path}, hasCode={HasCode}, codeLength={CodeLength}, hasState={HasState}, stateLength={StateLength}, hasError={HasError}, error={Error}, errorDescription={ErrorDescription}, hasCorrelationCookie={HasCorrelationCookie}.",
                    scheme,
                    request.Path.Value,
                    request.Query.ContainsKey("code"),
                    request.Query["code"].ToString().Length,
                    request.Query.ContainsKey("state"),
                    request.Query["state"].ToString().Length,
                    request.Query.ContainsKey("error"),
                    request.Query["error"].ToString(),
                    request.Query["error_description"].ToString(),
                    hasCorrelationCookie);

                context.HandleResponse();
                context.Response.Redirect(failureRedirectPath + QueryString.Create("externalLoginError", "okta"));
                return Task.CompletedTask;
            };
        }

        private static bool IsEmailClaim(string claimType)
        {
            return string.Equals(claimType, "email", StringComparison.OrdinalIgnoreCase)
                || string.Equals(claimType, System.Security.Claims.ClaimTypes.Email, StringComparison.OrdinalIgnoreCase);
        }
    }
}
