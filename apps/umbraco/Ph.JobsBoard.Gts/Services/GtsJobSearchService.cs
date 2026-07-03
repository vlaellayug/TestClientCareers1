using System.Text;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Html;
using Ph.Gts.Api.Models;
using Ph.Gts.Api.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Ph.BasePackage.Extensions;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Service for searching jobs using GTS
    /// </summary>
    public sealed class GtsJobSearchService : IJobSearchService<AzureJobResult>
    {
        private readonly GtsSearchService gtsSearchService;
        private readonly IVariationContextAccessor variationContextAccessor;

        public GtsJobSearchService(GtsSearchService gtsSearchService, IVariationContextAccessor variationContextAccessor)
        {
            this.gtsSearchService = gtsSearchService;
            this.variationContextAccessor = variationContextAccessor;
        }

        public async Task<IJobSearchResponse<AzureJobResult>> SearchJobsAsync(JobSearchCriteria criteria, string? culture = null, bool useCache = false, bool disableSettingOfSession = false, bool includeFacets = false, CancellationToken ct = default)
        {
            // this will need refining

            var gtsSearchCriteria = new GtsSearchCriteria()
            {
                PageSize = criteria.PageSize,
                PageNumber = criteria.CurrentPage,
                SearchTerm = criteria.SearchTerm,
                Teams = criteria.Team,
                Address = !string.IsNullOrEmpty(criteria.UserLocation) ? criteria.UserLocation : criteria.Location.FirstOrDefault(),
                SearchMode = SearchJobsRequest.Types.SearchMode.JobSearch,
                JobViewBreadth = JobView.Full,
                ContractTypes = criteria.ContractType,
                WorkPatterns = criteria.WorkPattern,
                LatLng = criteria.LatitudeLongitude,
                Radius = criteria.Radius,
                DiversificationLevel = SearchJobsRequest.Types.DiversificationLevel.Disabled
            };

            var response = await gtsSearchService.SearchJobsAsync(gtsSearchCriteria, disableSettingOfSession: disableSettingOfSession, cancellationToken: ct);

            var gtsResponse = new GtsJobSearchResponse(criteria, response, variationContextAccessor.VariationContext?.Culture);

            if (criteria.DebugMode)
            {
                gtsResponse.DebugInfo = BuildDebugInfo(gtsResponse.Criteria, gtsSearchCriteria, gtsResponse.TotalCount, culture);
            }

            return gtsResponse;
        }

        private static IHtmlContent BuildDebugInfo(JobSearchCriteria criteria, GtsSearchCriteria options, long totalCount, string? culture)
        {
            StringBuilder info = new StringBuilder();
            info.AppendLine("<h2>Debug Info</h2>");
            info.AppendFormat("<p>Total: <code>{0}</code></p>", totalCount);

            info.AppendLine("<h3>Search Criteria</h3>");

            foreach (var item in criteria.ToDictionary())
            {
                info.AppendFormat("{0} = <code>{1}</code><br />", item.Key, item.Value);
            }

            info.AppendFormat("<br /><pre>{0}</pre>", criteria.ToQueryString());

            info.AppendFormat("<br>GTS Search Mode: {0}", options.SearchMode);
            info.AppendFormat("<br>Culture: {0}", culture);
            info.AppendFormat("<br>Companies: {0}", string.Join(", ", options.Companies));
            info.AppendFormat("<br>Enable Broadening: {0}", options.EnableBroadening);
            info.AppendFormat("<br>Diversification Level: {0}", options.DiversificationLevel);
            info.AppendFormat("<br>Job View Breadth: {0}", options.JobViewBreadth);
            info.AppendFormat("<br>Address: {0}", options.Address);
            info.AppendFormat("<br>Custom Ranking: {0}", options.CustomRanking);
            info.AppendFormat("<br>Lat/Lng: {0}", options.LatLng);
            info.AppendFormat("<br>Radius: {0}", options.Radius);

            info.AppendFormat("<br>GTS Paging: Size = <code>{0}</code>, Page Number = <code>{1}</code>", options.PageSize.ToString(), options.PageNumber);

            return info.ToHtmlString();
        }
    }
}
