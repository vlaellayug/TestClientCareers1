using Microsoft.Extensions.DependencyInjection;
using Ph.Ats.Greenhouse.Services;
using Ph.Ats.SmartRecruiters.Services;
using Ph.Ats.Workday;
using Ph.Ats.Workday.Services;
using Ph.Import.Ats.CompositeAts.Mappers;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.Rest;

namespace Ph.Import.Ats.CompositeAts
{
    /// <summary>
    /// Used to register the ATS services with DI. Note that common services are registered in <see cref="ComposerCommon"/>
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/using-ioc
    /// </remarks>
    [AtsProvider("CompositeAts")]
    [IndexProvider(IndexProviderType.AzureSearch)]
    public sealed class CompositeComposer : IAtsProviderComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            var services = builder.Services;

            services.Configure<ImportConfig>(x => x.DataSourceName = "Composite ATS");

            services.AddWorkdayReportServices(builder.Config, WorkdayReportClientPreference.PreferJsonWhenOAuth);
            services.AddScoped<WorkdayMapper>();

            builder.Services.AddScoped<IGreenhouseJobBoardService, GreenhouseJobBoardService>();
            builder.Services.AddScoped<JobDataService>();
            builder.Services.AddScoped<GreenhouseMapper>();

            builder.Services.AddScoped<ITokenService, Ph.Ats.SmartRecruiters.HttpRest.OAuthTokenService>();
            builder.Services.AddScoped<PostingService>();
            builder.Services.AddScoped<SmartMapper>();

            services.AddScoped<IExternalDataService<CompositeImportModel>, CompositeVacancyService>();
            services.AddTransient<IContentMapperService<AzureJob, CompositeImportModel>, CompositeContentMapperService>();
            services.AddTransient<IContentManagementService<AzureJob, CompositeImportModel>, CompositeManagementService>();
            services.AddTransient<IImportService<AzureJob>, CompositeImportService<CompositeImportModel>>();
            services.AddTransient<ILookupGenerationService<AzureJob>, CompositeLookupGenerationService>();
        }
    }
}
