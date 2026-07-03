using Microsoft.Extensions.DependencyInjection;
using Ph.Modules.HeadlessPreview.Models;
using Ph.Modules.HeadlessPreview.Services;

namespace Ph.Modules.HeadlessPreview.Extensions
{
    /// <summary>
    /// Extension methods for registering Headless Preview services with Umbraco.
    ///
    /// This module is a customized implementation based on the Our.Umbraco.HeadlessPreview package
    /// (https://github.com/jesperweber/Our.Umbraco.HeadlessPreview). It has been brought in-house
    /// to allow for:
    /// - Project-specific URL template customization
    /// - Simplified configuration via existing FrontendConfig settings
    /// - Removal of the database-backed configuration dashboard
    /// - Direct code modifications without waiting for package updates
    /// </summary>
    public static class HeadlessPreviewExtensions
    {
        /// <summary>
        /// Adds Headless Preview services using the default <see cref="TemplateUrlConfigurator"/>.
        /// Configuration is read from FrontendConfig (BaseUrl and PreviewSecretKey settings).
        /// Calling this method enables headless preview in the Umbraco backoffice.
        /// </summary>
        /// <param name="builder">The Umbraco builder.</param>
        /// <returns>The builder for chaining.</returns>
        public static IUmbracoBuilder AddHeadlessPreview(this IUmbracoBuilder builder)
        {
            RegisterCoreServices(builder);
            builder.Services.AddSingleton<ITemplateUrlConfigurator, TemplateUrlConfigurator>();
            return builder;
        }

        /// <summary>
        /// Adds Headless Preview services with a custom <see cref="ITemplateUrlConfigurator"/> implementation.
        /// Use this overload when you need to customize the preview URL template format.
        /// Calling this method enables headless preview in the Umbraco backoffice.
        /// </summary>
        /// <typeparam name="TConfigurator">The custom configurator type.</typeparam>
        /// <param name="builder">The Umbraco builder.</param>
        /// <returns>The builder for chaining.</returns>
        public static IUmbracoBuilder AddHeadlessPreview<TConfigurator>(this IUmbracoBuilder builder)
            where TConfigurator : class, ITemplateUrlConfigurator
        {
            RegisterCoreServices(builder);
            builder.Services.AddSingleton<ITemplateUrlConfigurator, TConfigurator>();
            return builder;
        }

        /// <summary>
        /// Registers core services shared by all AddHeadlessPreview overloads.
        /// </summary>
        private static void RegisterCoreServices(IUmbracoBuilder builder)
        {
            // Enable headless preview by setting the options flag
            builder.Services.Configure<HeadlessPreviewOptions>(options => options.Enabled = true);
            builder.Services.AddSingleton<ITemplateUrlParser, TemplateUrlParser>();
        }
    }
}
