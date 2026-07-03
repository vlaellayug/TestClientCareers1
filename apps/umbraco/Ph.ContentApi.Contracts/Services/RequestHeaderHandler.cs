using Microsoft.AspNetCore.Http;

namespace Ph.ContentApi.Contracts.Services
{
    public abstract class RequestHeaderHandler
    {
        private readonly IHttpContextAccessor httpContextAccessor;

        protected RequestHeaderHandler(IHttpContextAccessor httpContextAccessor) => this.httpContextAccessor = httpContextAccessor;

        protected string? GetHeaderValue(string headerName) => this.httpContextAccessor.HttpContext?.Request.Headers[headerName];
    }
}
