using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// The default implementation that assumes the ATS doesn't support returning a raw response
    /// This can be overriden by other implementations that do
    /// </summary>
    public sealed class DefaultRawAtsResponseService : IRawAtsResponseService
    {
        public bool SupportsRawResponse => false;

        public Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken) => throw new NotImplementedException();
    }
}
