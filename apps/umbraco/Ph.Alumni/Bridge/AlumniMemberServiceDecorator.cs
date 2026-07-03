using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ph.Alumni.Data;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;

namespace Ph.Alumni.Bridge;

/// <summary>
/// Decorates <see cref="IMemberService"/> so the auth flows (Restrict
/// Public Access and OAuth2 token issuance) resolve alumni alongside
/// real members. Only the five lookup methods those flows use are
/// alumni-aware (<see cref="GetByKey"/>, <see cref="GetByUsername"/>,
/// <see cref="GetByEmail"/>, <see cref="GetAllRoles(int)"/>,
/// <see cref="GetAllRoles(string)"/>); every other method passes through.
/// </summary>
/// <remarks>
/// Bridge is intentionally narrow. Do NOT add list / search overrides:
/// the alumni DAL is awaited via sync-over-async because <see cref="IMemberService"/>
/// is sync, which is fine for the handful of per-request auth hits but
/// would exhaust the thread pool on high-cardinality reads. Build alumni
/// search directly against <see cref="IAlumniDataAccess"/> instead.
/// </remarks>
public sealed class AlumniMemberServiceDecorator : IMemberService
{
    private readonly IMemberService inner;
    private readonly IAlumniDataAccess alumni;
    private readonly IServiceProvider services;
    private readonly AlumniMemberProjector projector;
    private readonly ILogger<AlumniMemberServiceDecorator> logger;

    public AlumniMemberServiceDecorator(
        IMemberService inner,
        IAlumniDataAccess alumni,
        IServiceProvider services,
        AlumniMemberProjector projector,
        ILogger<AlumniMemberServiceDecorator> logger)
    {
        this.inner = inner;
        this.alumni = alumni;
        this.services = services;
        this.projector = projector;
        this.logger = logger;
    }

    /// <summary>
    /// Resolve the member-type service lazily. Direct constructor injection of
    /// <see cref="IMemberTypeService"/> creates a circular dependency at startup
    /// because Umbraco's <c>MemberTypeService</c> takes an <see cref="IMemberService"/>
    /// of its own — which is now this decorator. Resolving on demand happens
    /// after both services are constructed and cached, so no cycle.
    /// </summary>
    private IMemberType? ResolveMemberType()
    {
        try
        {
            var memberTypeService = services.GetRequiredService<IMemberTypeService>();
            return memberTypeService.Get(Constants.Conventions.MemberTypes.DefaultAlias)
                   ?? memberTypeService.GetAll().FirstOrDefault();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[AlumniBridge] Failed to resolve a default member type for alumni projection.");
            return null;
        }
    }

    private IMember? TryProject(AlumniRecord? record)
        => record is null ? null : projector.Project(record, ResolveMemberType());

    // ---------- Intercepted reads ----------

    public IMember? GetByKey(Guid id)
    {
        var real = inner.GetByKey(id);
        if (real is not null) return real;
        var record = alumni.GetByKeyAsync(id).GetAwaiter().GetResult();
        return TryProject(record);
    }

    public IMember? GetById(int id)
    {
        // Negative ids are the alumni id-space (see AlumniMemberProjector.ToMemberId).
        if (AlumniMemberProjector.FromMemberId(id) is int alumniId)
        {
            var record = alumni.GetByIdAsync(alumniId).GetAwaiter().GetResult();
            return TryProject(record);
        }
        return inner.GetById(id);
    }

    public IMember? GetByUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;
        var real = inner.GetByUsername(username);
        if (real is not null) return real;
        var record = alumni.GetByEmailAsync(username).GetAwaiter().GetResult();
        return TryProject(record);
    }

    public IMember? GetByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var real = inner.GetByEmail(email);
        if (real is not null) return real;
        var record = alumni.GetByEmailAsync(email).GetAwaiter().GetResult();
        return TryProject(record);
    }

    /// <summary>
    /// Returns the role / member-group names a member belongs to. The headless
    /// Content API access check (<c>ContentApiMemberAccessService.HasMemberAccess</c>)
    /// calls this with the projected member's int id and matches the result
    /// against the saved Restrict-Public-Access rule values. So when the id
    /// belongs to the alumni id-space we project the alumni's umbrella group.
    /// </summary>
    public IEnumerable<string> GetAllRoles(int memberId)
    {
        if (AlumniMemberProjector.FromMemberId(memberId) is int alumniId)
        {
            var record = alumni.GetByIdAsync(alumniId).GetAwaiter().GetResult();
            return ResolveAlumniRoles(record);
        }
        return inner.GetAllRoles(memberId);
    }

    /// <summary>
    /// Same logic as <see cref="GetAllRoles(int)"/> but keyed by username
    /// (alumni email) — used by the runtime path that resolves the current
    /// member by their cookie/bearer username before checking access.
    /// </summary>
    public IEnumerable<string> GetAllRoles(string username)
    {
        var real = inner.GetAllRoles(username)?.ToArray() ?? Array.Empty<string>();
        if (real.Length > 0) return real;

        if (string.IsNullOrWhiteSpace(username)) return Array.Empty<string>();
        var record = alumni.GetByEmailAsync(username).GetAwaiter().GetResult();
        return ResolveAlumniRoles(record);
    }

    private static string[] ResolveAlumniRoles(AlumniRecord? record)
    {
        if (record is null) return Array.Empty<string>();
        if (record.StatusEnum != AlumniStatus.Active) return Array.Empty<string>();
        // Umbrella group every active alumni belongs to.
        return new[] { AlumniMemberClaims.AlumniMembersGroupName };
    }

    // ---------- IMemberService passthrough ----------
    // Forwarded as-is, so cmsMember-only. In particular Exists(...) and
    // GetMembersByEmail(...) below are NOT alumni-aware; don't use them
    // for duplicate-detection or identity-validation flows that need to
    // see alumni. Use the intercepted GetByKey / GetByUsername / GetByEmail
    // / GetAllRoles methods above for that.

    public IEnumerable<IMember> GetAll(long pageIndex, int pageSize, out long totalRecords, string orderBy, Direction orderDirection, string? memberTypeAlias = null, string filter = "")
        => inner.GetAll(pageIndex, pageSize, out totalRecords, orderBy, orderDirection, memberTypeAlias, filter);

    public IEnumerable<IMember> GetAll(long pageIndex, int pageSize, out long totalRecords, string orderBy, Direction orderDirection, bool orderBySystemField, string? memberTypeAlias, string filter)
        => inner.GetAll(pageIndex, pageSize, out totalRecords, orderBy, orderDirection, orderBySystemField, memberTypeAlias, filter);

    public IMember CreateMember(string username, string email, string name, string memberTypeAlias)
        => inner.CreateMember(username, email, name, memberTypeAlias);

    public IMember CreateMember(string username, string email, string name, IMemberType memberType)
        => inner.CreateMember(username, email, name, memberType);

    public IMember CreateMemberWithIdentity(string username, string email, string name, string memberTypeAlias)
        => inner.CreateMemberWithIdentity(username, email, name, memberTypeAlias);

    public IMember CreateMemberWithIdentity(string username, string email, string name, IMemberType memberType)
        => inner.CreateMemberWithIdentity(username, email, name, memberType);

    public IMember CreateMemberWithIdentity(string username, string email, IMemberType memberType)
        => inner.CreateMemberWithIdentity(username, email, memberType);

    public int Count(string? memberTypeAlias = null) => inner.Count(memberTypeAlias);

    public bool Exists(int id) => inner.Exists(id);

    public IEnumerable<IMember> GetMembersByMemberType(string memberTypeAlias) => inner.GetMembersByMemberType(memberTypeAlias);
    public IEnumerable<IMember> GetMembersByMemberType(int memberTypeId) => inner.GetMembersByMemberType(memberTypeId);
    public IEnumerable<IMember> GetMembersByGroup(string memberGroupName) => inner.GetMembersByGroup(memberGroupName);
    public IEnumerable<IMember> GetAllMembers(params int[] ids) => inner.GetAllMembers(ids);

    public void DeleteMembersOfType(int memberTypeId) => inner.DeleteMembersOfType(memberTypeId);

    public IEnumerable<IMember> FindMembersByDisplayName(string displayNameToMatch, long pageIndex, int pageSize, out long totalRecords, StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith)
        => inner.FindMembersByDisplayName(displayNameToMatch, pageIndex, pageSize, out totalRecords, matchType);

    public IEnumerable<IMember>? GetMembersByPropertyValue(string propertyTypeAlias, string value, StringPropertyMatchType matchType = StringPropertyMatchType.Exact)
        => inner.GetMembersByPropertyValue(propertyTypeAlias, value, matchType);

    public IEnumerable<IMember>? GetMembersByPropertyValue(string propertyTypeAlias, int value, ValuePropertyMatchType matchType = ValuePropertyMatchType.Exact)
        => inner.GetMembersByPropertyValue(propertyTypeAlias, value, matchType);

    public IEnumerable<IMember>? GetMembersByPropertyValue(string propertyTypeAlias, bool value)
        => inner.GetMembersByPropertyValue(propertyTypeAlias, value);

    public IEnumerable<IMember>? GetMembersByPropertyValue(string propertyTypeAlias, DateTime value, ValuePropertyMatchType matchType = ValuePropertyMatchType.Exact)
        => inner.GetMembersByPropertyValue(propertyTypeAlias, value, matchType);

    public IEnumerable<IMember> GetMembersByEmail(string email) => inner.GetMembersByEmail(email);

    // ---------- IMembershipMemberService passthrough ----------

    public int GetCount(MemberCountType countType) => inner.GetCount(countType);

    public bool Exists(string username) => inner.Exists(username);

    public IMember CreateWithIdentity(string username, string email, string passwordValue, string memberTypeAlias)
        => inner.CreateWithIdentity(username, email, passwordValue, memberTypeAlias);

    public IMember CreateWithIdentity(string username, string email, string passwordValue, string memberTypeAlias, bool isApproved)
        => inner.CreateWithIdentity(username, email, passwordValue, memberTypeAlias, isApproved);

    public IMember? GetByProviderKey(object id) => inner.GetByProviderKey(id);

    public void Delete(IMember membershipUser) => inner.Delete(membershipUser);
    public void Save(IMember entity) => inner.Save(entity);
    public void Save(IMember entity, PublishNotificationSaveOptions publishNotificationSaveOptions) => inner.Save(entity, publishNotificationSaveOptions);
    public void Save(IEnumerable<IMember> entities) => inner.Save(entities);

    public IEnumerable<IMember> FindByEmail(string emailStringToMatch, long pageIndex, int pageSize, out long totalRecords, StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith)
        => inner.FindByEmail(emailStringToMatch, pageIndex, pageSize, out totalRecords, matchType);

    public IEnumerable<IMember> FindByUsername(string login, long pageIndex, int pageSize, out long totalRecords, StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith)
        => inner.FindByUsername(login, pageIndex, pageSize, out totalRecords, matchType);

    public IEnumerable<IMember> GetAll(long pageIndex, int pageSize, out long totalRecords)
        => inner.GetAll(pageIndex, pageSize, out totalRecords);

    // ---------- IMembershipRoleService passthrough ----------

    public void AddRole(string roleName) => inner.AddRole(roleName);
    public IEnumerable<IMemberGroup> GetAllRoles() => inner.GetAllRoles();
    // GetAllRoles(int) / GetAllRoles(string) are overridden above with alumni handling.
    public IEnumerable<int> GetAllRolesIds() => inner.GetAllRolesIds();
    public IEnumerable<int> GetAllRolesIds(int memberId) => inner.GetAllRolesIds(memberId);
    public IEnumerable<int> GetAllRolesIds(string username) => inner.GetAllRolesIds(username);
    public IEnumerable<IMember> GetMembersInRole(string roleName) => inner.GetMembersInRole(roleName);
    public IEnumerable<IMember> FindMembersInRole(string roleName, string usernameToMatch, StringPropertyMatchType matchType = StringPropertyMatchType.StartsWith)
        => inner.FindMembersInRole(roleName, usernameToMatch, matchType);

    public bool DeleteRole(string roleName, bool throwIfBeingUsed) => inner.DeleteRole(roleName, throwIfBeingUsed);

    public void AssignRole(string username, string roleName) => inner.AssignRole(username, roleName);
    public void AssignRoles(string[] usernames, string[] roleNames) => inner.AssignRoles(usernames, roleNames);
    public void DissociateRole(string username, string roleName) => inner.DissociateRole(username, roleName);
    public void DissociateRoles(string[] usernames, string[] roleNames) => inner.DissociateRoles(usernames, roleNames);
    public void AssignRole(int memberId, string roleName) => inner.AssignRole(memberId, roleName);
    public void AssignRoles(int[] memberIds, string[] roleNames) => inner.AssignRoles(memberIds, roleNames);
    public void DissociateRole(int memberId, string roleName) => inner.DissociateRole(memberId, roleName);
    public void DissociateRoles(int[] memberIds, string[] roleNames) => inner.DissociateRoles(memberIds, roleNames);
    public void ReplaceRoles(string[] usernames, string[] roleNames) => inner.ReplaceRoles(usernames, roleNames);
    public void ReplaceRoles(int[] memberIds, string[] roleNames) => inner.ReplaceRoles(memberIds, roleNames);
}
