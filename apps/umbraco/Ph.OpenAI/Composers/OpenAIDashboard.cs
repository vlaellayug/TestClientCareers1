using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Dashboards;

namespace Ph.OpenAI.Composers
{
    /// <summary>
    /// Registers the dashboard with Umbraco
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/extending/dashboards
    /// </remarks>
    public sealed class OpenAIDashboard : IDashboard
    {
        private readonly IOptions<FeaturesConfig> config;

        public OpenAIDashboard(IOptions<FeaturesConfig> config)
        {
            this.config = config;
        }

        public string Alias => "Ph.Dashboard.OpenAI";

        public string[] Sections =>
        [
            Constants.Applications.Content
        ];

        public string View => "/App_Plugins/Ph.Dashboard.OpenAI/openAI.html";

        public IAccessRule[] AccessRules
        {
            get
            {
                if (config.Value.OpenAI.LogTokenUsage)
                {
                    return Array.Empty<IAccessRule>();
                }

                return
                [
                    new AccessRule { Type = AccessRuleType.Deny, Value = Constants.Security.WriterGroupAlias },
                    new AccessRule { Type = AccessRuleType.Deny, Value = Constants.Security.EditorGroupAlias }
                ];
            }
        }
    }
}
