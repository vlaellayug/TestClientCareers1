using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.Gts.Api;
using Ph.Gts.Api.Services;
using Ph.Gts.Import.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Gts.Import.Controllers
{
    /// <summary>
    /// Controller for GTS specific dashboard management
    /// </summary>
    [PluginController("Vacancies")]
    public sealed class GtsApiController : UmbracoAuthorizedJsonController
    {
        private readonly IImportHubClientService hubClientService;
        private readonly GtsTenantService gtsTenantService;
        private readonly GtsCompanyService gtsCompanyService;
        private readonly IDataRespositoryService<Job> dataRespositoryService;
        private readonly ILogger<GtsApiController> logger;
        private readonly IOptions<GtsConfig> gtsConfig;
        private readonly ICacheManagementService<Job> cacheManagementService;

        public GtsApiController(IImportHubClientService hubClientService, GtsTenantService gtsTenantService, GtsCompanyService gtsCompanyService, IDataRespositoryService<Job> dataRespositoryService, ILogger<GtsApiController> logger, IOptions<GtsConfig> gtsConfig, ICacheManagementService<Job> cacheManagementService)
        {
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.gtsTenantService = gtsTenantService;
            this.gtsCompanyService = gtsCompanyService;
            this.dataRespositoryService = dataRespositoryService;
            this.logger = logger;
            this.gtsConfig = gtsConfig;
            this.cacheManagementService = cacheManagementService;
        }

        /// <summary>
        /// Gets all GTS tenants
        /// </summary>
        [HttpGet]
        public async Task<TenantResponse> GetTenants()
        {
            var response = new TenantResponse();

            Tenant? defaultTenant = null;

            try
            {
                defaultTenant = await gtsTenantService.GetDefaultTenantAsync();
            }
            catch
            {
                // likely the default tenant hasn't been configured
            }

            response.HasDefaultTenant = defaultTenant != null;

            var tenants = await gtsTenantService.ListTenantsAsync();

            response.Tenants = tenants.Select(x => new TenantInfo()
            {
                ExternalId = x.ExternalId,
                Name = x.Name,
                TenantId = x.TenantName.TenantId,
                ProjectId = x.TenantName.ProjectId,
                IsDefault = x.TenantName.TenantId == defaultTenant?.TenantName.TenantId
            }).OrderByDescending(x => x.IsDefault);

            return response;
        }

        /// <summary>
        /// Gets all GTS companies
        /// </summary>
        [HttpGet]
        public async Task<CompanyResponse> GetCompanies()
        {
            var response = new CompanyResponse();

            Company? defaultCompany = null;

            try
            {
                defaultCompany = await gtsCompanyService.GetDefaultCompanyAsync();
            }
            catch
            {
                // likely the default company doesn't exist
            }

            response.HasDefaultCompany = defaultCompany != null;

            try
            {
                var companies = await gtsCompanyService.ListCompaniesInDefaultTenantAsync();

                response.Companies = companies.Select(x => new CompanyInfo()
                {
                    ExternalId = x.ExternalId,
                    Name = x.Name,
                    CompanyId = x.CompanyName.CompanyId,
                    DisplayName = x.DisplayName,
                    IsDefault = x.CompanyName.CompanyId == defaultCompany?.CompanyName.CompanyId
                }).OrderByDescending(x => x.IsDefault);
            }
            catch
            { 
                // cannot list companies; likely that default tenant has not been configured
            }

            return response;
        }

        /// <summary>
        /// Getst the company details for one company
        /// </summary>
        /// <param name="tenantId">The tenant identifier</param>
        /// <param name="companyId">The company identifier</param>
        /// <returns>A company or null if not found</returns>
        [HttpGet]
        public async Task<Company?> GetCompanyDetails(string tenantId, string companyId)
        {
            return await gtsCompanyService.GetCompanyAsync(new CompanyName(gtsConfig.Value.ProjectId, tenantId, companyId));
        }

        /// <summary>
        /// Creates a new tenant
        /// </summary>
        /// <param name="externalId">The external identifier</param>
        [HttpPost]
        public async Task<AlertModel> CreateTenant(string externalId)
        {
            if (string.IsNullOrEmpty(externalId))
            {
                return new AlertModel(AlertType.Danger, "The external ID cannot be empty");
            }

            try
            {
                var result = await gtsTenantService.CreateTenantAsync(externalId);
                return new AlertModel(AlertType.Success, $"Created new tenant with name {result.Name}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GTS: Error attempting to create new Tenant with External ID of {externalId}", externalId);
                return new AlertModel(AlertType.Danger, ex.Message);
            }
        }

        /// <summary>
        /// Deletes a tenant from the default project
        /// </summary>
        /// <param name="tenantId">The Id of the tenant in the default project</param>
        [HttpPost]
        public async Task<AlertModel> DeleteTenant(string tenantId)
        {
            if (string.IsNullOrEmpty(tenantId))
            {
                return new AlertModel(AlertType.Danger, "The Tenant ID cannot be empty");
            }

            try
            {
                await gtsTenantService.DeleteTenantAsync(tenantId);
                gtsCompanyService.ClearCache();
                return new AlertModel(AlertType.Success, $"Deleted tenant {tenantId}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GTS: Error attempting to delete Tenant with ID of {tenantId}", tenantId);
                return new AlertModel(AlertType.Danger, ex.Message);
            }
        }

        /// <summary>
        /// Deletes all vacancies across all companies
        /// </summary>
        [HttpPost]
        public async Task<AlertModel> DeleteVacancies()
        {
            try
            {
                gtsCompanyService.ClearCache();
                var vacancies = await dataRespositoryService.GetAllContentForComparison();
                var alert = await dataRespositoryService.DeleteContent(vacancies.Select(x => x.Name).ToList());


                var cacheFolder = cacheManagementService.GetCacheRootFolder();

                if (Directory.Exists(cacheFolder))
                {
                    await IOHelper.DeleteDirectoryRecursivelyWithRetriesAsync(cacheFolder, recreate: true);
                }

                return alert;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"GTS: Error attempting to delete vacancies via dashboard");
                return new AlertModel(AlertType.Danger, ex.Message);
            }
        }

        /// <summary>
        /// Creates a new company in the default tenant
        /// </summary>
        /// <param name="company">The company to create</param>
        [HttpPost]
        public async Task<AlertModel> CreateCompany([FromBody] Company company)
        {
            try
            {
                gtsCompanyService.ClearCache();
                var newCompany = await gtsCompanyService.CreateCompanyInDefaultTenantAsync(company);

                return new AlertModel(AlertType.Success, $"Successfully created the new company {company.DisplayName} ({company.ExternalId}) in default tenant");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"GTS: Error attempting to create new company via dashboard");
                return new AlertModel(AlertType.Danger, ex.Message);
            }
        }

        /// <summary>
        /// Deletes a company from the default tenant
        /// </summary>
        /// <param name="companyId">The Id of the company in the default tenant</param>
        [HttpPost]
        public async Task<AlertModel> DeleteCompany(string companyId)
        {
            if (string.IsNullOrEmpty(companyId))
            {
                return new AlertModel(AlertType.Danger, "The Company ID cannot be empty");
            }

            try
            {
                gtsCompanyService.ClearCache();
                await gtsCompanyService.DeleteCompanyAsync(CompanyName.FromProjectTenantCompany(gtsConfig.Value.ProjectId, gtsConfig.Value.TenantId, companyId));
                return new AlertModel(AlertType.Success, $"Deleted company {companyId}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GTS: Error attempting to delete Company with ID of {companyId}", companyId);
                return new AlertModel(AlertType.Danger, ex.Message);
            }
        }

    }
}
