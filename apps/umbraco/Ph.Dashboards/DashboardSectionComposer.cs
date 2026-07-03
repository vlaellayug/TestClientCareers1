using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.Cognition.Translation.Services;
using Ph.Dashboards.Activity;
using Ph.Dashboards.Media;
using Ph.Dashboards.Sections;
using Ph.Dashboards.Services;
using Ph.Dashboards.Translate;
using Ph.Import.Core;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Dashboards;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Dashboards
{
    /// <summary>
    /// Composer for the dashboard etc.
    /// </summary>
    public sealed class DashboardSectionComposer : IComposer
    {
        /// <summary>
        /// Appends the section(s) to the list of sections
        /// </summary>

        public void Compose(IUmbracoBuilder builder)
        {
            var importConfig = builder.Config.GetPhSection(ImportConfig.ConfigSectionName);
            var provider = importConfig.GetValue<string>(ImportConfig.AtsProviderKey);

            // Sections

            if (!string.IsNullOrEmpty(provider) && !provider.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                builder.Sections().Append<VacanciesSection>(); // only add if a provider configured
            }


            builder.Sections().Append<SeoSection>();
            builder.Sections().Append<AnalyticsSection>();

            // Menu

            builder.AddNotificationHandler<MenuRenderingNotification, DictionaryNotificationHandler>();
            builder.AddNotificationHandler<MenuRenderingNotification, MediaNotificationHandler>();

            // DI

            builder.Services.AddTransient<PhSiteInitialisation>();
            builder.Services.AddSingleton<IPhHubClientService, PhHubClientService>();
            builder.Services.AddScoped<IDictionaryTranslationService, DictionaryTranslationService>();
            builder.Services.AddHttpClient<ContentGraderClientService>(client =>
            {
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                client.DefaultRequestHeaders.AddHappydanceUserAgent();
            });
            builder.Services.AddHttpClient<WelcomeApiContentService>(client =>
            {
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                client.DefaultRequestHeaders.AddHappydanceUserAgent();
            });
            builder.Services.AddScoped<IOpenAIUmbracoService, OpenAIUmbracoService>();
            builder.Services.AddScoped<ActivityService>();
            builder.Services.AddScoped<UserReferencesService>();

            // Dashboards

            builder.Dashboards().Remove<ContentDashboard>();
        }
    }

    [Weight(-10)]
    public sealed class WelcomDashboard : IDashboard
    {
        public string Alias => "Ph.Dashboard.Welcome";

        public string[] Sections =>
        [
            Constants.Applications.Content
        ];

        public string View => "/App_Plugins/Ph.Dashboard.Welcome/welcome.html";

        public IAccessRule[] AccessRules => [];
    }

    [Weight(-9)]
    public sealed class HelpDashboard : IDashboard
    {
        public string Alias => "Ph.Dashboard.Help";

        public string[] Sections =>
        [
            Constants.Applications.Content
        ];

        public string View => "/App_Plugins/Ph.Dashboard.Help/help.html";

        public IAccessRule[] AccessRules => Array.Empty<IAccessRule>();
    }

    [Weight(99)]
    public sealed class EmbeddedScriptsDashboard : IDashboard
    {
        public string Alias => "Ph.Dashboard.Scripts";

        public string[] Sections =>
        [
            Constants.Applications.Content
        ];

        public string View => "/App_Plugins/Ph.Dashboard.Scripts/scripts.html";

        public IAccessRule[] AccessRules => [];
    }
}