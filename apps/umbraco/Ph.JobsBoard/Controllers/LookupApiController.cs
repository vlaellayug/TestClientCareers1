using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Http;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Controllers
{
    /// <summary>
    /// Used for AJAX updates of Locations
    /// </summary>
    /// <remarks>
    /// This is used by the /scripts/lookups.js to update interdependent select lists
    /// It will need to be added to ScriptsFooter section of JobBoard.cshtml
    /// API path is /JobsApi/GetLocationsForRegion etc
    /// </remarks>
    [InternalRequestsOnly]
    [AutoValidateAntiforgeryToken]
    [Route("JobsApi/[action]")]
    [Produces("application/json")]
    [ApiController]
    public sealed class LookupApiController : ControllerBase
    {
        private readonly IJobBoardDataService dataService;

        public LookupApiController(IJobBoardDataService jobBoardDataService)
        {
            this.dataService = jobBoardDataService;
        }

        /// <summary>
        /// Gets all locations for given regions
        /// </summary>
        [HttpPost]
        public IEnumerable<string> GetLocationsForRegion([FromBody] LookupData data)
        {
            if (data == null) return [];
            return dataService.GetLocations(data.Culture, regions: data.Values) ?? [];
        }

        /// <summary>
        /// Gets all locations for given countries
        /// </summary>
        [HttpPost]
        public IEnumerable<string> GetLocationsForCountry([FromBody] LookupData data)
        {
            if (data == null) return [];
            return dataService.GetLocations(data.Culture, countries: data.Values) ?? [];
        }

        /// <summary>
        /// Gets all regions for a given country name
        /// </summary>
        [HttpPost]
        public IEnumerable<string> GetRegionsForCountry([FromBody] LookupData data)
        {
            if (data == null) return [];
            return dataService.GetRegions(data.Culture, countries: data.Values) ?? [];
        }

        /// <summary>
        /// Gets all sub-teams for a given team name
        /// </summary>
        [HttpPost]
        public IEnumerable<string> GetSubTeamsForTeam([FromBody] LookupData data)
        {
            if (data == null) return [];
            return dataService.GetSubTeams(data.Culture, teams: data.Values) ?? [];
        }

        /// <summary>
        /// Used to hold the lookup data that is sent to the controller in the POST body
        /// </summary>
        public sealed class LookupData
        {
            /// <summary>
            /// The optional culture to use
            /// </summary>
            public string? Culture { get; set; }

            /// <summary>
            /// The selected values
            /// </summary>
            public string[] Values { get; set; } = [];
        }
    }
}
