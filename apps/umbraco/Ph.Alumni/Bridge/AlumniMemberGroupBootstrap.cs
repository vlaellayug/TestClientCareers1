using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace Ph.Alumni.Bridge;

/// <summary>
/// Idempotent boot-time hook that ensures the Umbraco Member Group every
/// alumni belongs to (<see cref="AlumniMemberClaims.AlumniMembersGroupName"/>)
/// exists. Editors pick this group in the Restrict Public Access dialog to
/// gate content for "any alumni"; the runtime check matches it against the
/// role claim our cookie carries for every signed-in alumni.
/// </summary>
public sealed class AlumniMemberGroupBootstrap : INotificationHandler<UmbracoApplicationStartingNotification>
{
    private readonly IMemberGroupService memberGroupService;
    private readonly ILogger<AlumniMemberGroupBootstrap> logger;

    public AlumniMemberGroupBootstrap(
        IMemberGroupService memberGroupService,
        ILogger<AlumniMemberGroupBootstrap> logger)
    {
        this.memberGroupService = memberGroupService;
        this.logger = logger;
    }

    public void Handle(UmbracoApplicationStartingNotification notification)
    {
        try
        {
            var existing = memberGroupService.GetByName(AlumniMemberClaims.AlumniMembersGroupName);
            if (existing is not null) return;

            var group = new MemberGroup { Name = AlumniMemberClaims.AlumniMembersGroupName };
            memberGroupService.Save(group);
            logger.LogInformation(
                "[AlumniBridge] Created Umbraco Member Group '{Name}' (id {Id}).",
                group.Name, group.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "[AlumniBridge] Failed to ensure Umbraco Member Group '{Name}' exists. " +
                "Editors won't be able to gate content for alumni until this group is created manually.",
                AlumniMemberClaims.AlumniMembersGroupName);
        }
    }
}
