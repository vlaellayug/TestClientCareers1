using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    public interface IDashboardMaintenanceService
    {
        Task<IEnumerable<AlertModel>> ClearJobCache(CancellationToken cancellationToken = default);

        string GetAtsConfig();

        DashboardConfig GetImportConfig();

        Task<string> GetImportLog(CancellationToken cancellationToken = default);

        Task<IEnumerable<AlertModel>> RegenerateLookups(HttpRequest request, CancellationToken cancellationToken = default);

        Task<IEnumerable<AlertModel>> VerifyJobCache(CancellationToken cancellationToken = default);

        Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken = default);

        bool SupportsRawResponse { get; }

        object? GetSearchState() => null;
    }
}