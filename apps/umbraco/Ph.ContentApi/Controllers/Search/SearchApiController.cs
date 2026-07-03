using Asp.Versioning;
using Examine;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.BasePackage.Core;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.Examine.Searcher;
using Ph.Modules;
using Umbraco.Cms.Web.Common;

namespace Ph.ContentApi.Controllers.Search
{
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Search)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("search")]
    public class SearchApiController : ApiControllerBase
    {
        private readonly IExamineSearcher examineSearcher;
        private readonly IUmbracoHelperAccessor umbracoHelperAccessor;
        private readonly IDefaultLanguageService defaultLanguageService;

        private static readonly List<SearchField> fieldsToSearch =
        [
            new(PhConstants.Content.NodeName, 20, 0.6f),
            new(PhConstants.Content.Heading, 10, 0.6f),
            new(PhConstants.Content.Heading, 10, 0.6f, invariant: true),
            new(PhConstants.Content.MetaKeywords, 3, 0.7f),
            new(PhConstants.Content.MetaDescription, 2, 0.9f),
            new(PhConstants.Content.ContentBlocks, 1, 0.9F),
            new(PhConstants.Content.BodyText, 1, 0.9f)
        ];

        public SearchApiController(IExamineSearcher examineSearcher, IHttpContextAccessor httpContextAccessor, IUmbracoHelperAccessor umbracoHelperAccessor, IDefaultLanguageService defaultLanguageService)
            : base(httpContextAccessor)
        {
            this.examineSearcher = examineSearcher;
            this.umbracoHelperAccessor = umbracoHelperAccessor;
            this.defaultLanguageService = defaultLanguageService;
        }

        /// <summary>
        /// Returns a site search results
        /// </summary>
        /// <returns></returns>
        [HttpGet("items")]
        [ProducesResponseType(typeof(SearchApiResponse), StatusCodes.Status200OK)]
        public IActionResult GetSiteSearch(string keywords, [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null)
        {
            var culture = defaultLanguageService.SetCultureOrDefault(acceptLanguage);
            var pageSize = 12;
            var page = 1;

            this.examineSearcher.StartNodeId = null;
            this.examineSearcher.AliasesToIgnore.Add("job");

            var searchResponse = this.examineSearcher.Search(keywords ?? string.Empty, fieldsToSearch, PhConstants.Search.ExternalIndex, culture);

            this.umbracoHelperAccessor.TryGetUmbracoHelper(out var umbracoHelper);

            List<SearchResultItem> results;

            if (searchResponse.HasResults && umbracoHelper != null)
            {
                var pagedResults = new Paging<SearchResult>(searchResponse.SearchResults, pageSize, page);

                results = new List<SearchResultItem>((int)pagedResults.TotalItems);

                foreach (var result in pagedResults.Items)
                {
                    if (result.ToPublishedContent(umbracoHelper) is StandardContentModelBase content && content.IsPublished(culture))
                    {
                        var searchResultItem = new SearchResultItem
                        {
                            Id = content.Id,
                            Name = content.Name(culture) ?? content.Name,
                            Url = content.Url(culture),
                            Summary = content.Summary?.ToString() ?? "",
                            ContentType = content.ContentType.Alias,
                            Score = result.Score
                        };
                        results.Add(searchResultItem);
                    }
                }
            }
            else
            {
                results = [];
            }

            var response = new SearchApiResponse
            {
                TotalResults = searchResponse.TotalResults,
                HasResults = searchResponse.HasResults,
                Results = results,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)searchResponse.TotalResults / pageSize)
            };

            return Ok(response);
        }
    }
}
