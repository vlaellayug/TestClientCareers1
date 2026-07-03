using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Import.Core.Services;

namespace Ph.Azure.Import.Services
{
    public sealed class AzureSearchServiceInfo : IServiceInfo
    {
        private readonly IOptions<AzureSearchConfig> azureSearchConfig;

        public AzureSearchServiceInfo(IOptions<AzureSearchConfig> azureSearchConfig)
        {
            this.azureSearchConfig = azureSearchConfig;
        }

        /// <summary>
        /// Gets information about the Azure Search service 
        /// </summary>
        public Dictionary<string, string> GetServiceInfo()
        {
            return new Dictionary<string, string>
            {
                { "Search Service", "Azure Search"  },
                { "Search Endpoint", azureSearchConfig.Value.SearchServiceEndPoint.ToString() },
                { "Search Index", azureSearchConfig.Value.IndexName }
            };
        }
    }
}
