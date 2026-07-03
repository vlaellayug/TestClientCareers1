using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Service to return content from the external data service
    /// </summary>
    public interface IExternalDataService<INewContent>
    {
        /// <summary>
        /// Gets all data from the data source
        /// </summary>
        /// <returns>A collection of content</returns>
        Task<DataResponse<INewContent>> GetAllNewContentAsync(CancellationToken cancellationToken = default);
    }
}
