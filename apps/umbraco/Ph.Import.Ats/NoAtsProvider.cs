using Microsoft.Extensions.DependencyInjection;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats
{
    /// <summary>
    /// An empty ATS provider that does nothing
    /// We can use this when a job section isn't required - it hides the Vacancies section, too
    /// </summary>
    [AtsProvider("None")]
    public class NoAtsProvider : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.Configure<ImportConfig>(x => x.DataSourceName = "No ATS Provider");

            services.AddTransient<ILookupGenerationService<AzureJob>, EmptyLookupGenerationService<AzureJob>>();
        }
    }
}
