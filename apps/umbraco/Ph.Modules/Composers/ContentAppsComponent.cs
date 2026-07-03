using Microsoft.Extensions.Configuration;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.Membership;

namespace Ph.Modules.Composers
{
    /// <summary>
    /// This registers the Content Apps with DI
    /// </summary>
    public sealed class ContentAppsComponent : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var settings = builder.Config.GetPhSection(FeaturesConfig.ConfigSectionName);
            var featuresConfig = settings.Get<FeaturesConfig>() ?? new FeaturesConfig();

            builder.ContentApps().Append<PhSeoApp>();

            if (featuresConfig.ContentGrader)
            {
                builder.ContentApps().Append<PhContentGraderApp>();
            }

            if (featuresConfig.OpenAI.BlogSuggester)
            {
                builder.ContentApps().Append<PhBlogSuggesterApp>();
            }
        }
    }

    /// <summary>
    /// The Ph SEO Content app
    /// </summary>
    public sealed class PhSeoApp : IContentAppFactory
    {
        private static readonly string[] aliasesToHide = ["pageNotFound", "siteSearch", "jobSaved", "jobXmlFeed", "job", "redirect", "siteSettings", "cookieCategory", "widgetFolder"];

        public ContentApp? GetContentAppFor(object source, IEnumerable<IReadOnlyUserGroup> userGroups)
        {
            // only show app on specific items
            if (source is IContent content && !content.ContentType.IsElement && (content.TemplateId > 0 || !content.HasIdentity) && !aliasesToHide.Contains(content.ContentType.Alias))
            {
                var app = new ContentApp
                {
                    Alias = "phSeoApp",
                    Name = "SEO",
                    Icon = "icon-pulse",
                    View = "/App_Plugins/Ph.SeoApp/seoApp.html",
                    Weight = 5,
                    Active = true
                };

                return app;
            }

            return null;
        }
    }

    /// <summary>
    /// The Ph Grader Content app
    /// </summary>
    public sealed class PhContentGraderApp : IContentAppFactory
    {
        private static readonly string[] aliasesToShow = ["blogPost"];

        public ContentApp? GetContentAppFor(object source, IEnumerable<IReadOnlyUserGroup> userGroups)
        {
            // only show app on specific items
            if (source is IContent content && aliasesToShow.Contains(content.ContentType.Alias))
            {
                var app = new ContentApp
                {
                    Alias = "phContentGrader",
                    Name = "Grader",
                    Icon = "icon-scan",
                    View = "/App_Plugins/Ph.ContentGrader/contentGrader.html",
                    Weight = 5,
                    Active = true
                };

                return app;
            }

            return null;
        }
    }

    /// <summary>
    /// The Ph Blog Suggester Content App (that uses OpenAI)
    /// </summary>
    public sealed class PhBlogSuggesterApp : IContentAppFactory
    {
        private static readonly string[] aliasesToShow = ["blogCategory"];

        public ContentApp? GetContentAppFor(object source, IEnumerable<IReadOnlyUserGroup> userGroups)
        {
            // only show app on specific items
            if (source is IContent content && aliasesToShow.Contains(content.ContentType.Alias))
            {
                var app = new ContentApp
                {
                    Alias = "phBlogSuggester",
                    Name = "Ideas",
                    Icon = "icon-lightbulb",
                    View = "/App_Plugins/Ph.OpenAI/blogSuggester.html",
                    Weight = 5,
                    Active = true
                };

                return app;
            }

            return null;
        }
    }
}
