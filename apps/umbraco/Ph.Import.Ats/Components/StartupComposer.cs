using Ph.Import.Core.Composing;
using Umbraco.Cms.Core.Composing;

namespace Ph.Import.Ats.Components
{
    public class StartupComposer : IComposer
    {
        /// <summary>
        /// Register the start up component that runs when the application starts
        /// </summary>
        public void Compose(IUmbracoBuilder builder)
        {
            // Always append the generic component
            builder.Components().Append<StartupComponent>();
        }
    }
}