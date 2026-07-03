using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ph.Azure.Import.Services;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Email;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Examine.Searcher;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Modules.Blog;
using Ph.Modules.Composers.Notifications;
using Ph.Modules.Composers.RoleBasedHidingNotification;
using Ph.Modules.Events;
using Ph.Modules.Events.Beamery;
using Ph.Modules.Events.Configuration;
using Ph.Modules.Events.Umbraco;
using Ph.Modules.Language;
using Ph.Modules.Meta;
using Ph.Modules.Services;
using Ph.Modules.Survey;
using Ph.Rest;
using Ph.Video.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Modules.Composers
{
    /// <summary>
    /// Registers composers for DI
    /// </summary>
    /// <remarks>
    /// See https://our.umbraco.com/documentation/reference/using-ioc/
    /// Note lifetime and use appropriate scope. If not sure use Transient.
    /// </remarks>
    public sealed class RegisterComposers : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.AddMailServices();

            builder.AddSiteServices();

            services.AddAzureSearchServices();

            builder.AddCustomNotifications();
        }
    }

    public static class ServiceExtensions
    {
        /// <summary>
        /// Registers the common site-level services
        /// </summary>
        public static void AddSiteServices(this IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.AddSingleton<ISiteService, SiteService>();
            services.AddSingleton<ILanguageSettings, LanguageSettings>();
            services.AddSingleton<ILanguageService, LanguageService>();
            services.AddSingleton<IMetaDataService, UmbracoMetaDataService>();
            services.AddSingleton<IDefaultLanguageService, DefaultLanguageService>();

            services.AddScoped<ISessionManager, SessionManager>();
            services.AddScoped<BlogService>();
            services.AddScoped<EventsService>();

            services.AddTransient<IQueryBuilder, LuceneQueryBuilder>();
            services.AddTransient<IExamineSearcher, ExamineSearcher>();
            services.AddTransient<IEmailBuilder, EmailBuilder>();

            services.AddSingleton<IVideoParserService, VideoParserService>();
            services.AddSingleton<IContentSecurityPolicyService, ContentSecurityPolicyService>();

            services.AddRecurringBackgroundJob<EventsManagementBackgroundService>();

            builder.Services.AddScoped<BeameryEventsService>();
            builder.Services.AddScoped<IBeameryEventsService>(sp => sp.GetRequiredService<BeameryEventsService>());

            // Configure Events provider
            var eventsConfig = builder.Config.GetPhSection(EventsConfig.ConfigSectionName).Get<EventsConfig>()
                ?? new EventsConfig();

            builder.Services.Configure<EventsConfig>(builder.Config.GetPhSection(EventsConfig.ConfigSectionName));

            // Register the service resolver (always available, handles provider selection at runtime)
            builder.Services.AddScoped<IEventLookupsServiceResolver, EventLookupsServiceResolver>();

            if (eventsConfig.IsProvider(EventsProviderType.Beamery))
            {
                // Beamery events: map IEventLookupsService to the already-registered BeameryEventsService
                builder.Services.AddScoped<IEventLookupsService>(sp => sp.GetRequiredService<BeameryEventsService>());
                builder.Services.TryAddScoped<IEventLookupGenerationService, EventLookupGenerationService>();
            }
            else
            {
                // Umbraco events (default): map IEventLookupsService to the already-registered EventsService
                builder.Services.AddScoped<IEventLookupsService>(sp => sp.GetRequiredService<EventsService>());
                builder.Services.TryAddScoped<IEventLookupGenerationService, NullEventLookupGenerationService>();
            }
        }

        /// <summary>
        /// Registers the Azure Search related services.
        /// </summary>
        /// <remarks>
        /// This can be removed when integrating with GTS
        /// </remarks>
        public static void AddAzureSearchServices(this IServiceCollection services)
        {
            services.AddSingleton<IIndexManagementService, IndexManagementService>();
            services.AddSingleton<IDataRespositoryService<AzureJob>, AzureDataRepositoryService>();
            services.AddSingleton<IAzureSearchService, AzureSearchService>();
        }

        /// <summary>
        /// Adds email services
        /// </summary>
        public static void AddMailServices(this IServiceCollection services)
        {
            services.AddSingleton<IMailService, MailKitService>(); // you can also use FakeMailService if you want to test without sending
        }

        /// <summary>
        /// Adds custom notifications for when content changes
        /// </summary>
        /// <remarks>
        /// See https://our.umbraco.com/Documentation/Reference/Notifications/
        /// </remarks>
        public static IUmbracoBuilder AddCustomNotifications(this IUmbracoBuilder builder)
        {
            builder
                .AddNotificationHandler<ContentDeletingNotification, OnContentDeleting>()
                .AddNotificationHandler<ContentUnpublishingNotification, OnContentUnpublishing>()
                .AddNotificationHandler<MediaDeletingNotification, OnMediaDeleting>()
                .AddNotificationHandler<ContentSavingNotification, OnContentSaving>()
                .AddNotificationHandler<SendingContentNotification, OnTeamSurveyOverrideScaffold>()
                .AddNotificationHandler<ContentMovingToRecycleBinNotification, OnContentRecycling>()
                .AddNotificationHandler<MediaSavingNotification, OnMediaSaving>()
                .AddNotificationHandler<MediaMovingToRecycleBinNotification, OnMediaRecycling>()
                .AddNotificationHandler<ContentPublishedNotification, OnContentPublished>()
                .AddNotificationHandler<SendingContentNotification, OnDisablePreview>()
                .AddNotificationHandler<SendingContentNotification, OnDisableUnpublishButton>()
                .AddNotificationHandler<SendingMediaNotification, OnSendingMedia>()
                .AddNotificationHandler<SendingContentNotification, OnHidePropertiesForNonAdmin>()
                .AddNotificationHandler<SendingContentNotification, EventsProviderBlockFilterNotification>()
                .AddNotificationHandler<TreeNodesRenderingNotification, OnHideTreeNodesForNonAdmin>()
                .AddNotificationHandler<TreeNodesRenderingNotification, EventsProviderTreeRenderingNotification>()
                .AddNotificationHandler<ContentPublishingNotification, OnContentPublishing>()
                .AddNotificationHandler<LanguageDeletedNotification, LanguageCacheRefresher>()
                .AddNotificationHandler<LanguageSavedNotification, LanguageCacheRefresher>();
            return builder;
        }

        /// <summary>
        /// This adds a test REST client that uses https://httpstat.us/
        /// </summary>
        public static void AddTestRestClient(this IServiceCollection services)
        {
            services.AddHttpClient<TestRestClient>()
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler(HttpPolicies.DefaultRetryPolicy());
        }
    }
}

