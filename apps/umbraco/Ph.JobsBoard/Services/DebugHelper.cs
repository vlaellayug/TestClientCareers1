using Azure.Search.Documents;
using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Extensions;
using Ph.JobsBoard.Search;
using System.Text;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Helper class for building the Azure Search filters up
    /// </summary>
    public static class DebugHelper
    {
        public static IHtmlContent BuildDebugOptions(JobSearchCriteria criteria, SearchOptions options, long? totalCount, string? culture)
        {
            StringBuilder info = new StringBuilder();
            info.AppendLine("<h2>Debug Info</h2>");
            info.AppendFormat("<p>Total: <code>{0}</code></p>", totalCount ?? 0);

            info.AppendLine("<h3>Search Criteria</h3>");

            foreach (var item in criteria.ToDictionary())
            {
                info.AppendFormat("{0} = <code>{1}</code><br />", item.Key, item.Value);
            }

            info.AppendFormat("<br /><pre>{0}</pre>", criteria.ToQueryString());

            info.AppendFormat("<br>Azure Search Mode: {0}", options.SearchMode);
            info.AppendFormat("<br>Culture: {0}", culture);
            info.AppendFormat("<br>Azure Query Type: {0}", options.QueryType);
            info.AppendFormat("<br>Azure Scoring Profile: {0}", options.ScoringProfile);
            info.AppendFormat("<br>Minimum Index Coverage: {0}", options.MinimumCoverage ?? 100);
            info.AppendFormat("<br>Azure Filter: <code>{0}</code>", options.Filter);
            info.AppendFormat("<br>Azure Select: {0}", string.Join(", ", options.Select));

            if (options.ScoringParameters != null)
            {
                info.AppendFormat("<br>Azure Scoring Params: {0}", string.Join(", ", options.ScoringParameters));
            }

            if (options.ScoringStatistics != null)
            {
                info.AppendFormat("<br>Azure Scoring Stats: {0}", options.ScoringStatistics);
            }

            info.AppendFormat("<br>Azure Query Speller: {0}", options.QuerySpeller);

            if (options.SearchFields != null)
            {
                info.AppendFormat("<br>Azure Search Fields: {0}", string.Join(", ", options.SearchFields));
            }

            if (options.OrderBy != null)
            {
                info.AppendFormat("<br>Azure Order By: {0}", string.Join(", ", options.OrderBy));
            }

            info.AppendFormat("<br>Azure Paging: Size = <code>{0}</code>, Skip = <code>{1}</code>", options.Size, options.Skip);

            return info.ToHtmlString();
        }
    }
}