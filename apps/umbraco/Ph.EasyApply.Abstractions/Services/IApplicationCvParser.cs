using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Abstractions.Services
{
    /// <summary>
    /// Parses a CV into a normalized candidate data contract.
    /// </summary>
    public interface IApplicationCvParser
    {
        /// <summary>
        /// Parses the supplied CV request and returns normalized candidate data.
        /// </summary>
        Task<ApplicationCvParseResult> ParseAsync(ApplicationCvParseRequest request, CancellationToken ct = default);
    }
}
