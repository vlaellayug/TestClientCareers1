using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.ContentApi.Contracts;

namespace Ph.ContentApi.Contracts.Services
{
    public sealed class ApiAccessService : RequestHeaderHandler
    {
        private readonly IOptions<ContentApiConfig> config;

        public ApiAccessService(IHttpContextAccessor httpContextAccessor, IOptions<ContentApiConfig> config) : base(httpContextAccessor)
        {
            this.config = config;
        }

        public bool HasPublicAccess() => this.config.Value.ApiKey?.Equals(GetHeaderValue(ApiConstants.Header.ApiKey)) ?? false;
    }
}
