using Microsoft.AspNetCore.Http;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Services.Abstractions
{
    public interface IApplicationUrlService
    {
        string? GetApplicationUrl(AzureJob job, string? culture, IQueryCollection? querystring = null);
    }
}
