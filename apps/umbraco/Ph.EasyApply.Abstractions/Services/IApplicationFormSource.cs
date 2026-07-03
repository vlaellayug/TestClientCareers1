using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Abstractions.Services
{
    /// <summary>
    /// Resolves provider-specific application form seed data from the appropriate source.
    /// </summary>
    public interface IApplicationFormSource
    {
        /// <summary>
        /// Gets the provider handled by this source.
        /// </summary>
        ApplicationFormProvider Provider { get; }

        /// <summary>
        /// Gets the form seed data for the supplied request.
        /// </summary>
        Task<ApplicationFormSourceData> GetFormSourceDataAsync(ApplicationFormSourceRequest request, CancellationToken ct);
    }
}
