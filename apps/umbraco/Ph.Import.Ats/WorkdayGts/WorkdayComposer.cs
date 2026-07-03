using Google.Cloud.Talent.V4;
using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.Workday;
using Ph.Ats.Workday.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.WorkdayGts
{
    /// <summary>
    /// Used to register the GTS Workday services with DI.
    /// Note that common services are registered in <see cref="ComposerCommon"/> and <see cref="GtsComposerCommon"/>.
    /// Note we inherit from <see cref="IAtsProviderComposer"/> now.
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/using-ioc
    /// </remarks>
    [AtsProvider("Workday")]
    [IndexProvider(IndexProviderType.GTS)]
    public sealed class WorkdayComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.Configure<ImportConfig>(x => x.DataSourceName = "Workday GTS");
            services.AddWorkdayReportServices(builder.Config, WorkdayReportClientPreference.PreferJsonWhenOAuth);

            services.AddScoped<IExternalDataService<WorkdayImportModel>, WorkdayVacancyService>();
            services.AddTransient<IContentMapperService<Job, WorkdayImportModel>, WorkdayContentMapperService>();
            services.AddTransient<IContentManagementService<Job, WorkdayImportModel>, WorkdayManagementService>();
            services.AddTransient<IImportService<Job>, WorkdayImportService<WorkdayImportModel>>();
            services.AddTransient<ILookupGenerationService<Job>, WorkdayLookupGenerationService>();
            services.AddTransient<IDataRespositoryService<Job>, GtsDataRepositoryService>();
            services.AddSingleton<ICacheManagementService<Job>, GtsCacheManagementService>();
            services.AddTransient<IIntegrationInfoService, WorkdayGtsIntegrationCheckService>();
        }
    }
}
