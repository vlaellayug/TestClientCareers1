using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ph.Alumni.Auth;
using Ph.Alumni.BackOffice;
using Ph.Alumni.Bridge;
using Ph.Alumni.Data;
using Ph.Alumni.Data.Migrations;
using Ph.Alumni.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Auth.Abstractions.Access;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Web.Common.Security;

namespace Ph.Alumni.Composing;

public sealed class AlumniComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // AlumniOAuthClientSeeder is registered unconditionally so it can self-clean
        // the seeded OpenIddict client row when the feature is toggled off — otherwise
        // a stale client would leave the password-grant endpoint reachable even though
        // the alumni sign-in bridge is no longer wired up.
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, AlumniOAuthClientSeeder>();

        var features = builder.Config.GetPhSection(FeaturesConfig.ConfigSectionName).Get<FeaturesConfig>();
        if (features?.Alumni != true)
        {
            return;
        }

        // Migration runs on application start
        builder.AddNotificationHandler<UmbracoApplicationStartingNotification, AlumniMigrationComponent>();

        // Ensures the umbrella "Alumni Members" Umbraco Member Group exists so
        // editors can pick it in Restrict Public Access.
        builder.AddNotificationHandler<UmbracoApplicationStartingNotification, AlumniMemberGroupBootstrap>();

        // DAL — each call opens a fresh Umbraco scope, completes it, then disposes
        // (so writes actually commit). The scope wrapper exists because NPoco's
        // IDatabase doesn't own the underlying transaction — Umbraco's IScope does.
        // Registered as Singleton (matching IScopeProvider's lifetime) so consumers
        // anywhere on the lifetime spectrum — including Singleton services like the
        // IMemberService decorator — can take it as a dependency.
        // IClock is consumed by the DAL (for created/updated timestamps) and
        // by the auth services below, so register it before the DAL factory.
        builder.Services.AddSingleton<IClock, SystemClock>();

        builder.Services.AddSingleton<IAlumniDataAccess>(sp =>
        {
            var scopeProvider = sp.GetRequiredService<IScopeProvider>();
            var clock = sp.GetRequiredService<IClock>();
            return new AlumniDataAccess(
                () =>
                {
                    var scope = scopeProvider.CreateScope();
                    return new AlumniDbScope(scope.Database, () => scope.Complete(), scope);
                },
                clock);
        });

        // Replace the default member-only OAuth client binder with the alumni-
        // aware one so the authorize controller refuses to issue a code when
        // the cookie principal kind does not match the requested client.
        builder.Services.RemoveAll<IOAuthClientPrincipalBinder>();
        builder.Services.AddSingleton<IOAuthClientPrincipalBinder, AlumniOAuthClientPrincipalBinder>();

        // Auth services: password hashing, activation tokens, clock.
        builder.Services.Configure<AlumniAuthSettings>(
            builder.Config.GetPhSection(AlumniAuthSettings.ConfigSectionName));
        builder.Services.AddOptions<AlumniAuthSettings>().ValidateDataAnnotations().ValidateOnStart();
        builder.Services.TryAddSingleton<IPasswordHasher<AlumniRecord>, PasswordHasher<AlumniRecord>>();
        builder.Services.AddSingleton<IAlumniPasswordService, AlumniPasswordService>();
        builder.Services.AddSingleton<IAlumniActivationTokenService, AlumniActivationTokenService>();
        builder.Services.AddSingleton<IAlumniPasswordResetTokenService, AlumniPasswordResetTokenService>();
        // Token revoker depends on IOpenIddictTokenManager (scoped in
        // Umbraco's OpenIddict registration), so the revoker itself is
        // scoped. The reset service that consumes it is also scoped.
        builder.Services.AddScoped<IAlumniTokenRevoker, OpenIddictAlumniTokenRevoker>();
        builder.Services.AddScoped<IAlumniLoginService, AlumniLoginService>();
        builder.Services.AddScoped<IAlumniActivationService, AlumniActivationService>();
        builder.Services.AddScoped<IAlumniPasswordResetService, AlumniPasswordResetService>();
        builder.Services.AddScoped<IAlumniAccessRequestService, AlumniAccessRequestService>();
        builder.Services.AddSingleton<IAlumniEmailSender, AlumniEmailService>();
        builder.Services.AddSingleton<IAlumniTagService, AlumniTagService>();
        builder.Services.AddSingleton<IAlumniHistoricalTeamService, AlumniHistoricalTeamService>();
        builder.Services.AddSingleton<IAlumniDirectoryService, AlumniDirectoryService>();

        // [AlumniAccess] policy: bearer principal must carry the "Alumni Members"
        // role claim AND the underlying hdAlumni row must currently be Active.
        // The role claim alone is not enough. It only proves the principal once
        // held alumni access; an alumni that was disabled, locked out, or
        // deleted after their token was issued still presents the role until
        // the token expires. AlumniAccessRequirementHandler re-resolves sub
        // against the DAL on every request and rejects anything not Active.
        builder.Services.AddSingleton<IAuthorizationHandler, AlumniAccessRequirementHandler>();
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(AlumniAccessAttribute.PolicyName, policy =>
            {
                policy.AddAuthenticationSchemes(OpenIddict.Validation.AspNetCore.OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireRole(AlumniMemberClaims.AlumniMembersGroupName);
                policy.AddRequirements(new AlumniAccessRequirement());
            });
        });

        // Member-cookie bridge: replace Umbraco's IMemberManager / MemberManager with
        // an alumni-aware subclass that projects the current user from claims when
        // the cookie was issued for an alumni. Real Umbraco members continue to
        // flow through the base implementation.
        builder.Services.RemoveAll<IMemberManager>();
        builder.Services.RemoveAll<MemberManager>();
        builder.Services.AddScoped<MemberManager, AlumniMemberManager>();
        builder.Services.AddScoped<IMemberManager>(sp => sp.GetRequiredService<MemberManager>());

        // Sign-in manager bridge: route credential validation through
        // IAlumniLoginService when the supplied username belongs to an alumni.
        // Real Umbraco members fall through to the base implementation.
        builder.Services.RemoveAll<IMemberSignInManager>();
        builder.Services.RemoveAll<MemberSignInManager>();
        builder.Services.AddScoped<MemberSignInManager, AlumniMemberSignInManager>();
        builder.Services.AddScoped<IMemberSignInManager>(sp => sp.GetRequiredService<MemberSignInManager>());

        // Member-service bridge: decorate IMemberService so two runtime flows
        // see alumni alongside real members:
        //   1. ContentApiMemberAccessService.HasMemberAccess (Restrict Public
        //      Access checks at the Content API) — needs GetByKey + GetAllRoles(int).
        //   2. OAuth2TokenController (bearer token issuance) — needs
        //      GetByUsername / GetByEmail + GetAllRoles(string).
        // The back-office member picker (GetAll / Find*) is intentionally NOT
        // supported; editors gate alumni-protected pages by selecting the
        // "Alumni Members" Umbraco Member Group instead.
        // Decorator inherits the original IMemberService lifetime (Singleton in
        // Umbraco 13). All of its dependencies are Singleton-safe.
        builder.Services.AddSingleton<AlumniMemberProjector>();
        var memberServiceDescriptor = builder.Services.FirstOrDefault(d => d.ServiceType == typeof(IMemberService));
        var memberServiceConcreteType = memberServiceDescriptor?.ImplementationType;
        if (memberServiceDescriptor is null || memberServiceConcreteType is null)
        {
            // Without this swap, alumni never resolve through IMemberService:
            // ContentApiMemberAccessService.HasMemberAccess and OAuth2TokenController
            // both call IMemberService.GetAllRoles, so missing the decorator means
            // alumni role gating fails silently. Fail startup instead of shipping
            // a half-wired feature.
            throw new InvalidOperationException(
                "Ph.Alumni: cannot decorate IMemberService — descriptor not found or registered as a factory " +
                "(ImplementationType is null). The alumni bridge requires a concrete IMemberService registration " +
                "so the decorator can resolve the inner instance. Inspect the Umbraco service registration order " +
                "or adapt the swap to also handle ImplementationFactory descriptors.");
        }

        builder.Services.Remove(memberServiceDescriptor);
        // Re-register the concrete MemberService under its own type so the
        // decorator can resolve the inner without recursion. Keep its
        // original lifetime so any existing direct-resolves still behave.
        builder.Services.Add(new ServiceDescriptor(
            memberServiceConcreteType,
            memberServiceConcreteType,
            memberServiceDescriptor.Lifetime));
        builder.Services.Add(new ServiceDescriptor(
            typeof(IMemberService),
            sp => new AlumniMemberServiceDecorator(
                (IMemberService)sp.GetRequiredService(memberServiceConcreteType),
                sp.GetRequiredService<IAlumniDataAccess>(),
                sp,
                sp.GetRequiredService<AlumniMemberProjector>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AlumniMemberServiceDecorator>>()),
            memberServiceDescriptor.Lifetime));

        // Section
        builder.Sections().Append<AlumniSection>();
    }
}
