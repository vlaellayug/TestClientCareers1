using Microsoft.AspNetCore.Mvc;

namespace Ph.Import.Core.Runner
{
    /// <summary>
    /// Used to run an import process for a specific ATS and index provider combination.
    /// </summary>
    public interface IImportRunner
    {
        string ImportName { get; } // e.g. "Azure Search" / "Google Talent Solutions"

        /// <summary>
        /// Call to kick-off the import process.
        /// </summary>
        /// <param name="forceUpdate">Whether we force update jobs even if they seem unchanged</param>
        /// <param name="user">The email of the user running the import</param>
        /// <param name="baseUrl">The base URL of the site</param>
        /// <param name="requestUrl">The URL requesting the run</param>
        /// <param name="bypassSummarySkipRequested">When true, the &quot;Full Update&quot; dashboard mode was selected: every detail is fetched but hash compare still gates writes.</param>
        /// <param name="manualTrigger">When true, the import was triggered manually (vs. by the scheduler). The periodic refresh safety net is suppressed for manual runs.</param>
        /// <returns></returns>
        Task<IActionResult> RunImportAsync(bool forceUpdate, string? user, string baseUrl, string requestUrl, bool bypassSummarySkipRequested = false, bool manualTrigger = false);
    }
}