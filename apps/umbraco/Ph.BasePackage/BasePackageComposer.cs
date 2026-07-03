using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Ph.BasePackage
{
    /// <summary>
    /// Registers shared Ph.BasePackage services.
    /// </summary>
    public class BasePackageComposer : IComposer
    {
        /// <inheritdoc />
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddSingleton<IEnhancedLinkResolver, EnhancedLinkResolver>();
        }
    }
}
