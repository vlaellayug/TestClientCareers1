using Microsoft.AspNetCore.Http;

namespace Ph.EasyApply.Api.Services;

/// <summary>
/// Manages the correlation cookie used to group generic application submissions.
/// </summary>
public sealed class SubmissionGroupProvider : ISubmissionGroupProvider
{
    private const string SubmissionGroupCookieName = "__Secure-hd_generic_apply";

    public string GetOrCreate(HttpContext httpContext)
    {
        if (httpContext.Request.Cookies.TryGetValue(SubmissionGroupCookieName, out var existing) &&
            !string.IsNullOrWhiteSpace(existing) &&
            existing.Length <= 64)
        {
            return existing;
        }

        var gid = Guid.NewGuid().ToString("N");

        httpContext.Response.Cookies.Append(
            SubmissionGroupCookieName,
            gid,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = ApplicationApiConstants.Path.ApplicationBase,
                Expires = DateTimeOffset.UtcNow.AddDays(1)
            });

        return gid;
    }
}
