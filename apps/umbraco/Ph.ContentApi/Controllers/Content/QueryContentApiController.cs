using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Services;
using Ph.ContentApi.Auth.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Services;
using Ph.ContentApi.Services.Search;
using Ph.Modules.Services;
using Umbraco.Cms.Api.Common.ViewModels.Pagination;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Controllers.Content
{
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("content")]
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Content)]
    public class QueryContentApiController : ContentApiControllerBase
    {
        private readonly ISearchFilterParser searchFilterParser;
        private readonly ISearchQueryBuilder searchQueryBuilder;
        private readonly ISearchResultMapper searchResultMapper;
        private readonly IContentApiMemberAccessService memberAccessService;
        private readonly ILogger<QueryContentApiController> logger;

        public QueryContentApiController(
            IHttpContextAccessor httpContextAccessor,
            IContentJsonSerializationService contentJsonSerializationService,
            ISearchFilterParser searchFilterParser,
            ISearchQueryBuilder searchQueryBuilder,
            IDefaultLanguageService defaultLanguageService,
            ISearchResultMapper searchResultMapper,
            IContentApiMemberAccessService memberAccessService,
            ILogger<QueryContentApiController> logger,
            IPublicAccessService publicAccessService,
            IPublishedUrlProvider publishedUrlProvider)
            : base(httpContextAccessor, contentJsonSerializationService, defaultLanguageService, publicAccessService, publishedUrlProvider)
        {
            this.searchFilterParser = searchFilterParser ?? throw new ArgumentNullException(nameof(searchFilterParser));
            this.searchQueryBuilder = searchQueryBuilder ?? throw new ArgumentNullException(nameof(searchQueryBuilder));
            this.searchResultMapper = searchResultMapper ?? throw new ArgumentNullException(nameof(searchResultMapper));
            this.memberAccessService = memberAccessService ?? throw new ArgumentNullException(nameof(memberAccessService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Queries content using Examine index with filtering and sorting capabilities.
        /// </summary>
        /// <param name="fetch">Fetch related content (e.g., "ancestors:id", "children:path", "descendants:id")</param>
        /// <param name="filter">Array of filters in format "field:value" (e.g., "contentType:team", "name:john")</param>
        /// <param name="sort">Array of sorts in format "field:direction" (e.g., "name:asc", "updateDate:desc")</param>
        /// <param name="acceptLanguage">Accept-Language header for culture selection</param>
        /// <param name="skip">Number of items to skip for pagination</param>
        /// <param name="take">Number of items to return (default:10, max: 100)</param>
        /// <returns>Paged collection of content items</returns>
        [HttpGet]
        [ProducesResponseType(typeof(PagedViewModel<ApiContent>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Query(
            [FromQuery] string? fetch,
            [FromQuery] string[] filter,
            [FromQuery] string[] sort,
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            int skip = 0,
            int take = 10)
        {
            try
            {
                // Validate pagination parameters
                if (skip < 0)
                {
                    return BadRequest("Skip parameter must be non-negative");
                }

                if (take <= 0 || take > 100)
                {
                    return BadRequest("Take parameter must be between 1 and 100");
                }

                var parsedFilters = this.searchFilterParser.ParseFilters(filter ?? []);
                var parsedSorts = this.searchFilterParser.ParseSorts(sort ?? []);
                var parsedFetch = this.searchFilterParser.ParseFetch(fetch);

                if (parsedFilters == null)
                {
                    return BadRequest($"Invalid filter parameters. Use format 'field:value'. Allowed fields: {string.Join(", ", this.searchFilterParser.AllowedFilterFields)}");
                }

                if (parsedSorts == null)
                {
                    return BadRequest($"Invalid sort parameters. Use format 'field:direction' (asc/desc). Allowed fields: {string.Join(", ", this.searchFilterParser.AllowedSortFields)}");
                }

                if (!string.IsNullOrWhiteSpace(fetch) && parsedFetch == null)
                {
                    return BadRequest($"Invalid fetch parameter. Allowed values: {string.Join(", ", this.searchFilterParser.AllowedFetchValues)}");
                }

                var culture = DefaultLanguageService.SetCultureOrDefault(acceptLanguage);

                var searchResults = this.searchQueryBuilder.ExecuteQuery(parsedFetch, parsedFilters, parsedSorts, culture, skip, take);
                var model = await this.searchResultMapper.MapToApiContentAsync(searchResults, skip, take, this.memberAccessService);

                return Ok(model);
            }
            catch (Exception ex)
            {
                return InternalError(this.logger, ex, "content query execution");
            }
        }
    }
}
