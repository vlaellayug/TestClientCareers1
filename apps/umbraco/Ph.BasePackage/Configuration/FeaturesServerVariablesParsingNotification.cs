using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Registers the features config as Umbraco Server Variables.
    /// </summary>
    /// <remarks>
    /// These can be accessed in Angular via Umbraco.Sys.ServerVariables.phFeaturesConfig
    /// </remarks>
    public sealed class FeaturesServerVariablesParsingNotification : INotificationHandler<ServerVariablesParsingNotification>
    {
        private readonly FeaturesConfig config;

        public FeaturesServerVariablesParsingNotification(IOptions<FeaturesConfig> configOptions)
        {
            config = configOptions.Value;
        }

        public void Handle(ServerVariablesParsingNotification notification)
        {
            notification.ServerVariables.Add("phFeaturesConfig", config);
        }
    }
}
