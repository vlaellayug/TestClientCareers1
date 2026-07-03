using Microsoft.AspNetCore.Http;

namespace Ph.EasyApply.Api.Services
{
    /// <summary>
    /// Provides the submission-group cookie value used to correlate application attempts.
    /// </summary>
    public interface ISubmissionGroupProvider
    {
        string GetOrCreate(HttpContext httpContext);
    }
}
