using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models.HR.GetJobFamilyGroupsResponse;
using Ph.Ats.WorkdayDirect.Soap.Models.HR.GetLocationsResponse;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Queries Workday Human Resources (HR) endpoint
    /// This includes endpoints for getting locations and job family groups, which are used by other services to enrich their data.
    /// </summary>
    public sealed class HumanResourcesService : SoapServiceBase, IWorkdayHumanResourcesService
    {
        public HumanResourcesService(ISoapClient soapClient, ILogger<HumanResourcesService> logger, IOptions<WorkdayConfig> config, IImportHubClientService importHubClientService, IWebHostEnvironment webHostEnvironment)
            : base(soapClient, logger, config, importHubClientService, webHostEnvironment)
        {
        }

        /// <summary>
        /// Gets all Workday locations.
        /// </summary>
        public async Task<List<WorkdayLocation>> GetAllLocationsAsync(int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_Locations_Response, WorkdayLocation>(
                (response) => response.Response_Data.Location.Select(j => j.ToWorkdayLocation()).ToList(),
                (response) => response.Response_Data.Location,
                (response) => response.Response_Results,
                ServiceType.HumanResources,
                "Get_Locations_Request.xml",
                "locations",
                1,
                countPerPage,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Gets all job family groups from Workday.
        /// Includes a fallback mechanism: if the language-specific request is blocked by tenant configuration,
        /// it retries using the default language.
        /// </summary>
        public async Task<List<WorkdayJobFamilyGroup>> GetAllJobFamilyGroupsAsync(int countPerPage = DefaultPageSize, string? languageCode = null, CancellationToken cancellationToken = default)
        {
            try
            {
                // 1. Try to fetch using the requested language
                return await FetchPagedDataAsync<Get_Job_Family_Groups_Response, WorkdayJobFamilyGroup>(
                    (response) => response.Response_Data.Job_Family_Group.Select(j => j.ToWorkdayJobFamilyGroup()).ToList(),
                    (response) => response.Response_Data.Job_Family_Group,
                    (response) => response.Response_Results,
                    ServiceType.HumanResources,
                    "Get_Job_Family_Groups_Request.xml",
                    "job family groups",
                    1,
                    countPerPage,
                    languageCode: languageCode,
                    ct: cancellationToken
                );
            }
            catch (Exception ex) when (ShouldRetryWithDefaultLanguage(ex, languageCode))
            {
                // 2. If it fails with the specific "Not Authorized" / "Processing Error" and we aren't already using default...

                logger.LogWarning(ex, "Workday blocked 'Get_Job_Family_Groups' for language '{Language}'. Retrying with Default Language.", languageCode);

                // 3. Retry with languageCode set to NULL (Default)
                return await FetchPagedDataAsync<Get_Job_Family_Groups_Response, WorkdayJobFamilyGroup>(
                    (response) => response.Response_Data.Job_Family_Group.Select(j => j.ToWorkdayJobFamilyGroup()).ToList(),
                    (response) => response.Response_Data.Job_Family_Group,
                    (response) => response.Response_Results,
                    ServiceType.HumanResources,
                    "Get_Job_Family_Groups_Request.xml",
                    "job family groups (Fallback)",
                    1,
                    countPerPage,
                    languageCode: null, // << Force Default
                    ct: cancellationToken
                );
            }
        }

        /// <summary>
        /// Used to check connectivity to Workday and to check if there are any locations for this language
        /// </summary>
        public async Task<List<WorkdayLocation>> GetAllLocationsCheckAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_Locations_Response, WorkdayLocation>(
                (response) => response.Response_Data.Location.Select(j => j.ToWorkdayLocation()).ToList(),
                (response) => response.Response_Data.Location,
                (response) => response.Response_Results,
                ServiceType.HumanResources,
                "Get_Locations_Request.xml",
                "locations",
                pageNumber: 1,
                countPerPage: 1,
                recurse: false,
                maxIterations: 1,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }

        /// <summary>
        /// Used to check connectivty to Workday and check if Job family groups are accessible for this language
        /// </summary>
        public async Task<List<WorkdayJobFamilyGroup>> GetJobFamilyGroupsCheckAsync(string? languageCode = null, CancellationToken cancellationToken = default)
        {
            return await FetchPagedDataAsync<Get_Job_Family_Groups_Response, WorkdayJobFamilyGroup>(
                (response) => response.Response_Data.Job_Family_Group.Select(j => j.ToWorkdayJobFamilyGroup()).ToList(),
                (response) => response.Response_Data.Job_Family_Group,
                (response) => response.Response_Results,
                ServiceType.HumanResources,
                "Get_Job_Family_Groups_Request.xml",
                "job family groups",
                pageNumber: 1,
                countPerPage: 1,
                recurse: false,
                maxIterations: 1,
                languageCode: languageCode,
                ct: cancellationToken
            );
        }
    }
}