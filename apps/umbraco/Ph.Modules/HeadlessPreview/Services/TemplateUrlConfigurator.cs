using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;

namespace Ph.Modules.HeadlessPreview.Services
{
    /// <summary>
    /// Default implementation of <see cref="ITemplateUrlConfigurator"/> that builds
    /// the preview URL template using FrontendConfig settings.
    ///
    /// The generated template URL follows the format:
    /// {BaseUrl}{hostname}{slug}/preview?token={token}
    ///
    /// To customize the URL template, create a custom implementation of
    /// <see cref="ITemplateUrlConfigurator"/> and register it using
    /// <see cref="Extensions.HeadlessPreviewExtensions.AddHeadlessPreview{TConfigurator}"/>.
    /// </summary>
    public class TemplateUrlConfigurator : ITemplateUrlConfigurator
    {
        private readonly IOptions<FrontendConfig> frontendConfig;

        public TemplateUrlConfigurator(IOptions<FrontendConfig> frontendConfig)
        {
            this.frontendConfig = frontendConfig ?? throw new ArgumentNullException(nameof(frontendConfig));
        }

        /// <inheritdoc />
        public string Configure() => $"{frontendConfig.Value.BaseUrl}{{hostname}}{{slug}}/preview?token={{token}}";
    }
}
