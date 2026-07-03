using Google.Cloud.Talent.V4;
using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.FakeAtsGts
{
    /// <summary>
    /// Used to register the fake / mock services with DI. 
    /// Note we inherit from <see cref="IAtsProviderComposer"/> now.
    /// </summary>
    /// Faking it
    /// </remarks>
    [AtsProvider("FakeAts")]
    [IndexProvider(IndexProviderType.GTS)]
    public sealed class FakeImportComposer : IAtsProviderComposer
    {
        // Registers our fake / mock services

        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "Fake ATS GTS");

            builder.Services.Configure<FakeAtsConfig>(builder.Config.GetPhSection(FakeAtsConfig.ConfigSectionName));

            builder.Services.AddTransient<IExternalDataService<FakeVacancy>, FakeVacancyService>();

            builder.Services.AddTransient<IContentMapperService<Job, FakeVacancy>, FakeJobContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<Job, FakeVacancy>, FakeJobManagementService>();

            builder.Services.AddTransient<IImportService<Job>, FakeJobImportService<FakeVacancy>>();

            builder.Services.AddTransient<ILookupGenerationService<Job>, FakeLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, FakeVacancyService>();

            builder.Services.AddUnique<IAtsConfigService, FakeVacancyService>();

            builder.Services.AddUnique<IUrlGenerator<Job>, GtsJobUrlGenerator>();

            builder.Services.AddScoped<ISiteMapXmlService<Job>, GtsSiteMapXmlService>();

            builder.Services.AddTransient<IDataRespositoryService<Job>, GtsDataRepositoryService>();

            builder.Services.AddSingleton<ICacheManagementService<Job>, GtsCacheManagementService>();
        }
    }
}
