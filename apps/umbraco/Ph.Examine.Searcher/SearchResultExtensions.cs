using Examine;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Web.Common.UmbracoContext;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Static extension methods and helpers for search
    /// </summary>
    public static class SearchResultExtensions
    {
        /// <summary>
        /// Gets the type of index (Media, Content etc) that this result contains
        /// </summary>
        /// <param name="result">The search result</param>
        /// <returns>An IndexType</returns>
        public static IndexType GetIndexType(this SearchResult result)
        {
            if (result.Values["__IndexType"] == "media")
            {
                return IndexType.Media;
            }
            else if (result.Values["__IndexType"] == "content")
            {
                return IndexType.Content;
            }
            else
            {
                return IndexType.All;
            }
        }

        /// <summary>
        /// Gets the search result as published content
        /// </summary>
        /// <param name="result">The search result</param>
        /// <param name="umbracoContext">The Umbraco context</param>
        /// <returns></returns>
        public static IPublishedContent? GetContent(this SearchResult result, IUmbracoContext? umbracoContext)
        {
            if (umbracoContext == null)
            {
                return null;
            }

            return umbracoContext.Content?.GetById(Convert.ToInt32(result.Id));
        }

        /// <summary>
        /// Gets the URL for this result
        /// </summary>
        /// <param name="result">The search result</param>
        /// <param name="umbracoContext">The Umbraco context</param>
        /// <param name="urlMode">The optional URL mode</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>A string containing the URL (or # if no URL)</returns>
        public static string GetUrl(this SearchResult result, IUmbracoContext? umbracoContext, UrlMode urlMode = UrlMode.Default, string? culture = null)
        {
            var content = GetContent(result, umbracoContext);

            if (content != null)
            {
                return content.Url(culture, urlMode);
            }

            return "#";
        }

        /// <summary>
        /// Gets the URL of this result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="urlProvider">The URL Provider</param>
        /// <param name="urlMode">The optional URL mode</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>The URL</returns>
        public static string GetUrl(this SearchResult result, UrlProvider urlProvider, UrlMode urlMode = UrlMode.Default, string? culture = null)
        {
            string url = urlProvider.GetUrl(Convert.ToInt32(result.Id), urlMode, culture);

            if ((string.IsNullOrEmpty(url) || url == "#") && culture != null)
            {
                url = urlProvider.GetUrl(Convert.ToInt32(result.Id), urlMode);
            }

            return url;
        }

        /// <summary>
        /// Gets the score of a result normalised to a rough percentage
        /// </summary>
        /// <param name="result">The search result</param>
        /// <returns>A float containing the normalised score</returns>
        public static float GetNormalisedScore(this SearchResult result)
        {
            if (result.Score == 0)
            {
                return 0;
            }

            return (1 - (1 / (1 + result.Score))) * 100;
        }

        /// <summary>
        /// Gets a field name
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="fieldName">The field name</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>The field value</returns>
        public static string GetFieldName(this SearchResult result, string fieldName, string? culture = null)
        {
            string name = result[fieldName + ParserHelper.ConvertCultureToIndexFormat(culture)];

            if (string.IsNullOrEmpty(name))
            {
                if (!string.IsNullOrEmpty(culture))
                {
                    name = result.GetFieldName(fieldName);
                }

                if (string.IsNullOrEmpty(name))
                {
                    name = string.Empty;
                }
            }

            return name;
        }

        /// <summary>
        /// Gets the first field name with a value
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="culture">The culture</param>
        /// <param name="fieldNames">The field names</param>
        /// <returns>A value</returns>
        public static string GetFirstFieldNameWithValue(this SearchResult result, string? culture = null, params string[] fieldNames)
        {
            foreach (var field in fieldNames)
            {
                string value = result.GetFieldName(field, culture);

                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Gets the node name (eg. the page name) or if it's a job the heading
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>The nodeName value</returns>
        public static string GetNodeName(this SearchResult result, string? culture = null)
        {
            var alias = result.GetFieldName("__NodeTypeAlias");

            if (alias.InvariantEquals("job"))
            {
                return result.GetFieldName("heading", culture);
            }
            else
            {
                return result.GetFieldName("nodeName", culture);
            }
        }

        /// <summary>
        /// Gets the result as published content
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="umbHelper">The Umbraco Helper</param>
        /// <returns>The result as published content</returns>
        public static IPublishedContent? ToPublishedContent(this SearchResult result, UmbracoHelper umbHelper)
        {
            return umbHelper.Content(Convert.ToInt32(result.Id));
        }

        /// <summary>
        /// Gets the result as published content
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="umbracoContext">The current Umbraco context</param>
        /// <returns>The result as published content</returns>
        public static IPublishedContent? ToPublishedContent(this SearchResult result, UmbracoContext umbracoContext)
        {
            if (umbracoContext.Content == null)
            {
                return null;
            }

            return result.ToPublishedContent(umbracoContext.Content);
        }

        /// <summary>
        /// Gets the result as published content
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="cache">The published content cache</param>
        /// <returns>The result as published content</returns>
        public static IPublishedContent? ToPublishedContent(this SearchResult result, IPublishedContentCache cache)
        {
            return cache.GetById(Convert.ToInt32(result.Id));
        }

        /// <summary>
        /// Gets the search results as a collection of PublishedContent
        /// </summary>
        /// <param name="results">The results</param>
        /// <param name="umbHelper">The Umbraco helper</param>
        /// <returns>A collection of published content nodes</returns>
        public static IEnumerable<IPublishedContent?> ToPublishedContent(this IEnumerable<SearchResult> results, UmbracoHelper umbHelper)
        {
            if (results != null && results.Any())
            {
                foreach (var result in results)
                {
                    yield return result.ToPublishedContent(umbHelper);
                }
            }
        }
    }
}