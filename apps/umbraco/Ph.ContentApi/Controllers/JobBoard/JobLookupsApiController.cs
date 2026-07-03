using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.ContentApi.Controllers.JobBoard
{
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.JobBoard)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("joblookups")]
    public class JobLookupsApiController : ApiControllerBase
    {
        private readonly IJobBoardDataService jobBoardDataService;

        public JobLookupsApiController(IHttpContextAccessor httpContextAccessor, IJobBoardDataService jobBoardDataService)
            : base(httpContextAccessor)
        {
            this.jobBoardDataService = jobBoardDataService;
        }

        /// <summary>
        /// Returns a list of all contract type lookup values for the job board
        /// </summary>
        /// <returns></returns>
        [HttpGet("contracttypes")]
        [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
        public IActionResult GetContractTypes()
        {
            var contractTypes = jobBoardDataService.GetContractTypes();

            return Ok(contractTypes);
        }

        /// <summary>
        /// Returns a list of all country lookup values for the job board
        /// </summary>
        /// <returns></returns>
        [HttpGet("countries")]
        [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
        public IActionResult GetCountries()
        {
            var countries = jobBoardDataService.GetCountries();

            return Ok(countries);
        }

        /// <summary>
        /// Returns a list of all team lookup values for the job board
        /// </summary>
        /// <returns></returns>
        [HttpGet("teams")]
        [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
        public IActionResult GetTeams()
        {
            var teams = jobBoardDataService.GetTeams();

            return Ok(teams);
        }

        /// <summary>
        /// Returns a list of all sub team lookup values for the job board
        /// </summary>
        /// <returns></returns>
        [HttpGet("subteams")]
        [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
        public IActionResult GetSubTeams()
        {
            var subTeams = jobBoardDataService.GetSubTeams();

            return Ok(subTeams);
        }

        /// <summary>
        /// Returns a list of all team lookup values for the job board
        /// </summary>
        /// <returns></returns>
        [HttpGet("all")]
        [ProducesResponseType(typeof(JobSearchLookUps), StatusCodes.Status200OK)]
        public IActionResult GetAll()
        {
            var jobSearchLookUps = jobBoardDataService.GetJobSearchLookUps(JobSearchCriteria.Empty);

            return Ok(jobSearchLookUps);
        }
    }
}