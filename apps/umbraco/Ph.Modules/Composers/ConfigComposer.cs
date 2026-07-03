using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Modules.Composers
{
    /// <summary>
    /// Registers the configuration
    /// </summary>
    public sealed class ConfigComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<FeaturesConfig>(builder.Config.GetPhSection(FeaturesConfig.ConfigSectionName));

            builder.Services.Configure<ImagingConfig>(builder.Config.GetPhSection(ImagingConfig.ConfigSectionName));
            builder.Services.AddOptions<ImagingConfig>().ValidateDataAnnotations().ValidateOnStart();

            builder.Services.Configure<MailConfig>(builder.Config.GetPhSection(MailConfig.ConfigSectionName));
            builder.Services.AddOptions<MailConfig>().ValidateDataAnnotations().ValidateOnStart();

            builder.Services.Configure<PaginationConfig>(builder.Config.GetPhSection(PaginationConfig.ConfigSectionName));

            builder.Services.Configure<ContentGraderConfig>(builder.Config.GetPhSection(ContentGraderConfig.ConfigSectionName));
            builder.Services.AddOptions<ContentGraderConfig>().ValidateDataAnnotations().ValidateOnStart();

            builder.Services.Configure<ContentConfig>(builder.Config.GetPhSection(ContentConfig.ConfigSectionName));

            builder.Services.Configure<AnalyticsConfig>(builder.Config.GetPhSection(AnalyticsConfig.ConfigSectionName));

            builder.Services.Configure<EmailBuilderConfig>(builder.Config.GetPhSection(EmailBuilderConfig.ConfigSectionName));

            builder.Services.Configure<PersonalisationConfig>(builder.Config.GetPhSection(PersonalisationConfig.ConfigSectionName));
            builder.Services.AddOptions<PersonalisationConfig>().ValidateDataAnnotations().ValidateOnStart();

            builder.Services.Configure<GoogleConfig>(builder.Config.GetPhSection(GoogleConfig.ConfigSectionName));

            builder.Services.Configure<JobRedirectConfig>(builder.Config.GetPhSection(JobRedirectConfig.ConfigSectionName));

            builder.Services.Configure<DashboardConfig>(builder.Config.GetPhSection(DashboardConfig.ConfigSectionName));
            builder.Services.AddOptions<DashboardConfig>().ValidateDataAnnotations().ValidateOnStart();


            builder.Services.Configure<CspConfig>(builder.Config.GetPhSection(CspConfig.ConfigSectionName));

            builder.Services.Configure<PortalConfig>(builder.Config.GetPhSection(PortalConfig.ConfigSectionName));

            builder.Services.Configure<FrontendConfig>(builder.Config.GetPhSection(FrontendConfig.ConfigSectionName));

            builder.Services.Configure<RoleBasedHidingConfig>(builder.Config.GetPhSection(RoleBasedHidingConfig.ConfigSectionName));

            builder.AddNotificationHandler<ServerVariablesParsingNotification, FeaturesServerVariablesParsingNotification>();

            builder.Services.Configure<ContentApiConfig>(builder.Config.GetPhSection(ContentApiConfig.ConfigSectionName));
            builder.Services.AddOptions<ContentApiConfig>().ValidateDataAnnotations().ValidateOnStart();
        }
    }
}
