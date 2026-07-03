using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;

namespace Ph.Ats.Greenhouse.HttpRest
{
    /// <summary>
    /// Used to add authorisation header to Harvest REST requests
    /// </summary>
    /// <remarks>
    /// See https://developers.greenhouse.io/harvest.html
    /// </remarks>
    public sealed class HarvestTokenService : ApiKeyTokenService
    {
        protected override string CacheKeyName => "Harvest.AuthorisationKey";

        public HarvestTokenService(IOptions<HarvestConfig> config, AppCaches appCaches) : base(config, appCaches)
        {
        }
    }
}