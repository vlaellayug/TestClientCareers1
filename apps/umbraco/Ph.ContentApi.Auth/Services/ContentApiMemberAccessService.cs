using Microsoft.Extensions.Options;
using Ph.ContentApi.Auth.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Implementation of member access checking for protected content.
/// Uses Umbraco's IPublicAccessService to check content protection rules.
/// </summary>
internal sealed class ContentApiMemberAccessService : IContentApiMemberAccessService
{
    private readonly IContentApiAuthService authService;
    private readonly IPublicAccessService publicAccessService;
    private readonly IMemberService memberService;
    private readonly MemberAuthSettings settings;

    public ContentApiMemberAccessService(
        IContentApiAuthService authService,
        IPublicAccessService publicAccessService,
        IMemberService memberService,
        IOptions<MemberAuthSettings> settings)
    {
        this.authService = authService;
        this.publicAccessService = publicAccessService;
        this.memberService = memberService;
        this.settings = settings.Value;
    }

    /// <inheritdoc />
    public bool IsEnabled => settings.Enabled;

    /// <inheritdoc />
    public async Task<PublicAccessStatus> MemberHasAccessToAsync(IPublishedContent content)
    {
        if (!settings.Enabled)
        {
            return PublicAccessStatus.AccessAccepted;
        }

        if (!settings.RequireAuthForProtectedContent)
        {
            return PublicAccessStatus.AccessAccepted;
        }

        PublicAccessEntry? entry = publicAccessService.GetEntryForContent(content.Path);
        if (entry is null)
        {
            return PublicAccessStatus.AccessAccepted;
        }

        var member = await authService.GetCurrentMemberAsync();
        if (member is null)
        {
            return PublicAccessStatus.NotLoggedIn;
        }

        if (!member.IsApproved)
        {
            return PublicAccessStatus.NotApproved;
        }

        if (member.IsLockedOut)
        {
            return PublicAccessStatus.LockedOut;
        }

        return HasMemberAccess(entry, member)
            ? PublicAccessStatus.AccessAccepted
            : PublicAccessStatus.AccessDenied;
    }

    /// <inheritdoc />
    public async Task<List<IPublishedContent>> FilterAccessibleContentAsync(
        IEnumerable<IPublishedContent> contents)
    {
        if (!settings.Enabled || !settings.RequireAuthForProtectedContent)
        {
            return contents.ToList();
        }

        var accessible = new List<IPublishedContent>();
        foreach (var content in contents)
        {
            var status = await MemberHasAccessToAsync(content);
            if (status == PublicAccessStatus.AccessAccepted)
            {
                accessible.Add(content);
            }
        }

        return accessible;
    }

    private bool HasMemberAccess(PublicAccessEntry entry, MemberIdentityUser member)
    {
        var memberEntity = memberService.GetByKey(member.Key);
        if (memberEntity is null)
        {
            return false;
        }

        var memberRoles = memberService.GetAllRoles(memberEntity.Id);
        var memberUsername = member.UserName;

        foreach (var rule in entry.Rules)
        {
            if (rule.RuleType == Constants.Conventions.PublicAccess.MemberRoleRuleType)
            {
                if (memberRoles.Contains(rule.RuleValue))
                {
                    return true;
                }
            }
            else if (rule.RuleType == Constants.Conventions.PublicAccess.MemberUsernameRuleType)
            {
                if (string.Equals(memberUsername, rule.RuleValue, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
