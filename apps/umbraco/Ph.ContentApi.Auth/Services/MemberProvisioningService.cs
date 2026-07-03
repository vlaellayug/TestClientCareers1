using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.ContentApi.Auth.Configuration;
using Ph.ContentApi.Auth.Internal;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Implementation of member provisioning from external identity providers.
/// Creates new Umbraco members from OIDC claims and syncs group memberships.
/// </summary>
internal sealed class MemberProvisioningService : IMemberProvisioningService
{
    private readonly IMemberManager memberManager;
    private readonly IMemberService memberService;
    private readonly IMemberTypeService memberTypeService;
    private readonly IMemberGroupService memberGroupService;
    private readonly MemberAuthSettings settings;
    private readonly IMemberAuthProviderRegistry providerRegistry;
    private readonly ILogger<MemberProvisioningService> logger;

    public MemberProvisioningService(
        IMemberManager memberManager,
        IMemberService memberService,
        IMemberTypeService memberTypeService,
        IMemberGroupService memberGroupService,
        IOptions<MemberAuthSettings> settings,
        IMemberAuthProviderRegistry providerRegistry,
        ILogger<MemberProvisioningService> logger)
    {
        this.memberManager = memberManager;
        this.memberService = memberService;
        this.memberTypeService = memberTypeService;
        this.memberGroupService = memberGroupService;
        this.settings = settings.Value;
        this.providerRegistry = providerRegistry;
        this.logger = logger;
    }

    /// <inheritdoc />
    public async Task<MemberIdentityUser> FindOrCreateMemberAsync(
        OidcValidationResult oidcResult,
        string provider)
    {
        var existingMember = await memberManager.FindByEmailAsync(oidcResult.Email!);

        if (existingMember is not null)
        {
            await SyncMemberGroupsAsync(existingMember, oidcResult.Groups, provider);
            return existingMember;
        }

        logger.LogInformation("Auto-provisioning member from {Provider}: {Email}",
            provider, oidcResult.Email);

        var memberType = memberTypeService.Get(settings.DefaultMemberType);
        if (memberType is null)
        {
            throw new InvalidOperationException($"Member type '{settings.DefaultMemberType}' not found");
        }

        var username = oidcResult.Email!;

        var member = memberService.CreateMember(
            username,
            oidcResult.Email!,
            oidcResult.Name ?? oidcResult.Email!,
            memberType);

        if (member.HasProperty("externalProvider"))
        {
            member.SetValue("externalProvider", provider);
        }

        if (member.HasProperty("externalSubject"))
        {
            member.SetValue("externalSubject", oidcResult.Subject);
        }

        member.IsApproved = true;

        memberService.Save(member);

        if (!string.IsNullOrEmpty(settings.DefaultMemberGroup))
        {
            memberService.AssignRole(member.Id, settings.DefaultMemberGroup);
        }

        var identityUser = await memberManager.FindByEmailAsync(oidcResult.Email!);
        if (identityUser is not null)
        {
            await SyncMemberGroupsAsync(identityUser, oidcResult.Groups, provider);
        }

        return identityUser!;
    }

    private Task SyncMemberGroupsAsync(
        MemberIdentityUser member,
        string[]? idpGroups,
        string provider)
    {
        if (idpGroups is null || idpGroups.Length == 0)
        {
            return Task.CompletedTask;
        }

        if (string.IsNullOrEmpty(provider) || !providerRegistry.TryGet(provider, out var registration))
        {
            return Task.CompletedTask;
        }

        var providerSettings = registration.Settings;
        if (providerSettings.GroupMappings is null || providerSettings.GroupMappings.Count == 0)
        {
            return Task.CompletedTask;
        }

        var memberEntity = memberService.GetByKey(member.Key);
        if (memberEntity is null)
        {
            return Task.CompletedTask;
        }

        foreach (var idpGroup in idpGroups)
        {
            if (providerSettings.GroupMappings.TryGetValue(idpGroup, out var umbracoGroup))
            {
                var group = memberGroupService.GetByName(umbracoGroup);
                if (group is not null)
                {
                    memberService.AssignRole(memberEntity.Id, umbracoGroup);
                    logger.LogDebug("Assigned member {Email} to group {Group}",
                        member.Email, umbracoGroup);
                }
            }
        }

        return Task.CompletedTask;
    }
}
