using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Services;
using Ph.BasePackage.Extensions;
using System.Reflection.Metadata;
using Ph.BasePackage.Helpers;
using Ph.Ats.SuccessFactors.Config;

namespace Ph.Import.Ats.SuccessFactors
{
    /// <summary>
    /// Gets the configuration for SAP SuccessFactors for use in the ATS dashboard
    /// </summary>
    public class SapConfigService : IAtsConfigService
    {
        private readonly IOptions<SuccessFactorsConfig> config;

        public SapConfigService(IOptions<SuccessFactorsConfig> config)
        {
            this.config = config;
        }


        public string EndpointUrl => this.config.Value.ApiBaseUri.AbsoluteUri;

        public string Username => this.config.Value.AuthType + ": " + this.GetAuthUsername();

        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);


        private string GetAuthUsername()
        {
            switch (this.config.Value.AuthType)
            {
                case SapAuthType.BasicAuth:
                    return this.config.Value.BasicAuth.Username ?? string.Empty;

                case SapAuthType.OAuth:
                    return this.config.Value.OAuth.ClientId ?? string.Empty;

                case SapAuthType.OIDC:
                    return this.config.Value.OIDCAuth.ClientId ?? string.Empty;

                case SapAuthType.ApiKey:
                    return StringHelper.RedactString(this.config.Value.ApiKeyAuth.ApiKey, 6);

                default:
                    return string.Empty;
            }

        }
    }
}
