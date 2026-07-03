using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.Lever;
using Ph.Ats.Lever.Models;
using Ph.Ats.Lever.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Lever
{
    /// <summary>
    /// Registers Lever Import services with DI. Note that common services are registered in <see cref="ComposerCommon"/>
    /// </summary>
    [AtsProvider("Lever")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class LeverComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "Lever");

            builder.Services.AddOptions<LeverConfig>().ValidateDataAnnotations().ValidateOnStart();

            builder.Services.AddScoped<LeverPostingService>();

            builder.Services.AddScoped<LeverJobService>();

            builder.Services.AddScoped<IExternalDataService<LeverJob>, LeverVacancyService>();

            builder.Services.AddTransient<IContentMapperService<AzureJob, LeverJob>, LeverContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, LeverJob>, LeverManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, LeverImportService<LeverJob>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, LeverLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, LeverJobService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IAtsConfigService, LeverJobService>(ServiceLifetime.Transient);

            builder.Services.AddUnique<IRawAtsResponseService, LeverJobService>(ServiceLifetime.Transient);
        }
    }
}
