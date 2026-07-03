using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.EasyApply;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.FakeAts.EasyApply;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// Used to register the fake / mock services with DI for Azure search
    /// Note that common services are registered in <see cref="ComposerCommon"/> and <see cref="AzureComposerCommon"/>.
    /// Note we inherit from <see cref="IAtsProviderComposer"/> now.
    /// </summary>
    /// <remarks>
    /// Faking it
    /// </remarks>
    [AtsProvider("FakeAts")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class FakeImportComposer : IAtsProviderComposer
    {
        // Registers our fake / mock services

        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<ImportConfig>(x => x.DataSourceName = "Fake ATS");

            builder.Services.Configure<FakeAtsConfig>(builder.Config.GetPhSection(FakeAtsConfig.ConfigSectionName));

            builder.Services.AddTransient<IExternalDataService<FakeVacancy>, FakeVacancyService>();

            // MockAts implements IExternalDataWithSignals — register the capability service so the
            // dashboard exposes the "Fast" mode option. Singleton matches the Ashby/iCIMS pattern.
            builder.Services.AddUnique<IImportCapabilitiesService, MockAtsImportCapabilitiesService>(ServiceLifetime.Singleton);

            builder.Services.AddTransient<IContentMapperService<AzureJob, FakeVacancy>, FakeJobContentMapperService>();

            builder.Services.AddTransient<IContentManagementService<AzureJob, FakeVacancy>, FakeJobManagementService>();

            builder.Services.AddTransient<IImportService<AzureJob>, FakeJobImportService<FakeVacancy>>();

            builder.Services.AddTransient<ILookupGenerationService<AzureJob>, FakeLookupGenerationService>();

            builder.Services.AddUnique<IJobJsonService, FakeVacancyService>();

            builder.Services.AddUnique<IAtsConfigService, FakeVacancyService>();

            // Mock ATS integration-info service so the back-office integration-checks UI has something
            // to render when running on FakeAts.
            builder.Services.AddUnique<IIntegrationInfoService, MockIntegrationInfoService>();

            builder.Services.AddTransient<MockApplicationFormBuilder>();
            builder.Services.AddTransient<MockApplicationSubmissionMapper>();
            builder.Services.AddTransient<IApplicationProviderAdapter, MockApplicationProviderAdapter>();
            builder.Services.AddTransient<IApplicationFormSource, MockAzureApplicationFormSource>();
        }
    }
}
