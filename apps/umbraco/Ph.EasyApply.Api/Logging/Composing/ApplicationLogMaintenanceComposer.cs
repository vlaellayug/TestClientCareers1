using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Api.Logging.Models;
using Umbraco.Cms.Core.Composing;

namespace Ph.EasyApply.Api.Logging.Composing
{
    /// <summary>
    /// Composer to register application log maintenance services and hosted service for recurring tasks.
    /// </summary>
    public sealed class ApplicationLogMaintenanceComposer : IComposer
    {
        public sealed class ComponentComposer<ApplicationLoggingDataComponent>
        {
        }

        public void Compose(IUmbracoBuilder builder)
        {
            // Register the maintenance and storage services as singletons
            builder.Services.AddSingleton<IApplicationLogMaintenanceService, ApplicationLogMaintenanceService>();
            builder.Services.AddSingleton<IApplicationLogStorageService, ApplicationLogStorageService>();

            // Read feature config directly from configuration
            var features = new FeaturesConfig();
            builder.Config.BindPhSection(FeaturesConfig.ConfigSectionName, features);

            var enabled = features.ApplicationsFormsEnabled;

            if (!enabled)
            {
                // Do not register migrations or hosted service as apply forms are not enabled
                return;
            }

            // Register DB migrations / table creation component
            builder.Components().Append<ApplicationLoggingDataComponent>();

            // Bind options from configuration
            builder.Services.Configure<ApplicationLogMaintenanceOptions>(builder.Config.GetPhSection(ApplicationLogMaintenanceOptions.ConfigSectionName));

            // Register the hosted service to run the maintenance task
            builder.Services.AddHostedService<ApplicationLogMaintenanceHostedService>();
        }
    }
}
