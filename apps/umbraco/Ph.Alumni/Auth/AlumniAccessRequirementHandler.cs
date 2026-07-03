using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Ph.Alumni.Data;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Ph.Alumni.Auth;

/// <summary>
/// Authorization handler for <see cref="AlumniAccessRequirement"/>. Reads the
/// principal's <c>sub</c> claim (set by the alumni token endpoint to
/// <c>AlumniRecord.Key</c>), looks the row up, and succeeds only if the
/// alumni exists and <see cref="AlumniStatus.Active"/>. Anything else
/// (disabled, locked out, pending activation, deleted) is refused.
/// </summary>
public sealed class AlumniAccessRequirementHandler : AuthorizationHandler<AlumniAccessRequirement>
{
    private readonly IAlumniDataAccess dal;
    private readonly ILogger<AlumniAccessRequirementHandler> logger;

    public AlumniAccessRequirementHandler(IAlumniDataAccess dal, ILogger<AlumniAccessRequirementHandler> logger)
    {
        this.dal = dal;
        this.logger = logger;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AlumniAccessRequirement requirement)
    {
        var subClaim = context.User.FindFirst(Claims.Subject)?.Value;
        if (!Guid.TryParse(subClaim, out var key))
        {
            logger.LogWarning("[AlumniAccess] principal had no parseable sub claim");
            return;
        }

        var record = await dal.GetByKeyAsync(key);
        if (record is null)
        {
            logger.LogWarning("[AlumniAccess] alumni {Key} not found", key);
            return;
        }

        if (record.StatusEnum != AlumniStatus.Active)
        {
            logger.LogWarning("[AlumniAccess] alumni {Key} is not active (status={Status})", key, record.StatusEnum);
            return;
        }

        context.Succeed(requirement);
    }
}
