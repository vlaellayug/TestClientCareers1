using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.Recognitions.Database;
using Ph.Recognitions.Sections;
using Ph.Recognitions.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace Ph.Recognitions.Composers
{
    public class RegisterComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var settings = builder.Config.GetPhSection(FeaturesConfig.ConfigSectionName);
            var config = settings.Get<FeaturesConfig>();

            if (config?.Recognitions ?? false)
            {
                // Registers the config and validates
                builder.Services.Configure<RecognitionsConfig>(builder.Config.GetPhSection(RecognitionsConfig.ConfigSectionName));

                // Adds a notification handler for the database migration
                builder.AddNotificationHandler<UmbracoApplicationStartingNotification, RunRecognitionsDatabaseMigration>();

                builder.Sections().Append<RecognitionsSection>();
            }

            // Used to persist recognitions.
            builder.Services.AddTransient<IStorageService, DatabaseStorageService>();

            builder.Services.AddScoped<IEmailBuilderService, EmailBuilderService>();

            // Adds a notification when the content tree is rendering so we can remove certain nodes when recognitions is disabled
            builder.AddNotificationHandler<TreeNodesRenderingNotification, RecognitionsTreeRenderingNotification>();

            SetupCors(builder);
        }

        private static void SetupCors(IUmbracoBuilder builder)
        {
            var recognitionsSettings = builder.Config.GetPhSection(RecognitionsConfig.ConfigSectionName);
            var recognitionsConfig = recognitionsSettings.Get<RecognitionsConfig>();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(RecognitionsConfig.CorsPolicyName, policy =>
                {
                    if (recognitionsConfig?.CorsAllowedDomains?.Any() ?? false)
                    {
                        policy.WithOrigins(recognitionsConfig.CorsAllowedDomains).AllowAnyHeader().AllowAnyMethod();
                    }
                });
            })
            .Configure<UmbracoPipelineOptions>(options =>
            {
                options.AddFilter(new UmbracoPipelineFilter("Cors", postRouting: app => app.UseCors()));
            });
        }
    }
}
