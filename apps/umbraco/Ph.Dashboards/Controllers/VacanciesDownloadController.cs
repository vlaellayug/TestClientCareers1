using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Services;
using Ph.Dashboards.Sections;
using Ph.Import.Core.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// Controller for downloading stuff from Vacancies dashboard
    /// </summary>
    [PluginController(VacanciesSettings.SectionName)]
    public sealed class VacanciesDownloadController : UmbracoAuthorizedApiController
    {
        private readonly IDashboardMaintenanceService dashboardMaintenanceService;

        public VacanciesDownloadController(IDashboardMaintenanceService dashboardMaintenanceService)
        {
            this.dashboardMaintenanceService = dashboardMaintenanceService;
        }

        /// <summary>
        /// Gets whether the configured <see cref="IRawAtsResponseService"/> supports retieving the raw ATS response
        /// </summary>
        /// <returns>True or false</returns>
        [HttpGet]
        public bool SupportsRawAtsResponse() => dashboardMaintenanceService.SupportsRawResponse;

        /// <summary>
        /// Gets the raw ATS response as a download
        /// </summary>
        /// <returns></returns>
        /// <exception cref="NotSupportedException"></exception>
        [HttpGet]
        public Task<IActionResult> DownloadRawAtsResponse(CancellationToken cancellationToken = default)
        {
            if (dashboardMaintenanceService.SupportsRawResponse)
            {
                return dashboardMaintenanceService.GetRawAtsResponse(cancellationToken);
            }

            throw new NotSupportedException("The ATS does not support downloading raw response");
        }
    }
}
