using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Abstractions.Services
{
    /// <summary>
    /// Provides generic application form content from the CMS or another editorial source.
    /// </summary>
    public interface IApplicationFormContentProvider
    {
        /// <summary>
        /// Gets the generic application form content for the supplied request.
        /// </summary>
        Task<ApplicationFormContentDto> GetContentAsync(ApplicationFormContentRequest request, CancellationToken ct);
    }
}