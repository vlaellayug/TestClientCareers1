using Microsoft.AspNetCore.Http;
using Ph.Modules.NotFound;

namespace Ph.Modules.Services
{
    /// <summary>
    /// Service for populating extra 404 page content
    /// </summary>
    public interface INotFoundService
    {
        Task PopulateModel(PageNotFound pageNotFound, HttpRequest request, bool isJobDetail, string culture, bool probablyABot = false, CancellationToken cancellationToken = default);

        Task DeleteCacheOnNotFoundJob(HttpRequest request, string culture, CancellationToken cancellationToken = default);
    }
}