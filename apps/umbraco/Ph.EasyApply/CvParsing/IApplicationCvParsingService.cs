using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.CvParsing
{
    /// <summary>
    /// Coordinates generic CV parsing for the application API.
    /// </summary>
    public interface IApplicationCvParsingService
    {
        /// <summary>
        /// Parses a CV file into normalized candidate data.
        /// </summary>
        Task<ApplicationCvParseResult> ParseAsync(ApplicationCvParseRequest request, CancellationToken ct = default);

        /// <summary>
        /// Parses a base64 encoded CV file into normalized candidate data.
        /// </summary>
        Task<ApplicationCvParseResult> ParseBase64Async(ApplicationCvParseBase64Request request, CancellationToken ct = default);
    }
}
