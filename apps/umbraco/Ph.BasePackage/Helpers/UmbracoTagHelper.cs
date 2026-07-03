using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.Helpers
{
    public static class UmbracoTagHelper
    {
        /// <summary>
        /// Escapes a tag for passing as a param
        /// </summary>
        public static string EscapeTag(string tag) => tag != null ? tag.Replace("&", "_and_").Replace(" ", "_") : string.Empty;

        /// <summary>
        /// Unescapes a tag to put it back to normal
        /// </summary>
        public static string UnEscapeTag(string tag) => tag != null ? tag.Replace("_and_", "&").Replace("_", " ") : string.Empty;


        /// <summary>
        /// Rewrites a URL to append a tag to it
        /// </summary>
        /// <param name="url">The original url</param>
        /// <param name="tag">The tag to append</param>
        /// <returns>A rewritten URL</returns>
        public static string RewriteUrlWithTag(string url, string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return url;
            }

            var link = string.Format("{0}tag/{1}/", url, Uri.EscapeDataString(EscapeTag(tag).ToLower()));

            return link;
        }

        /// <summary>
        /// Rewrites the URL of a node by appending the tag to it
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="tag">The tag to append</param>
        /// <param name="culture">Optional culture</param>
        /// <returns>A rewritten url</returns>
        public static string RewriteUrlWithTag(IPublishedContent node, string tag, string? culture = null)
        {
            return RewriteUrlWithTag(node.Url(culture: culture), tag);
        }

        /// <summary>
        /// Rewrites the URL of a node by appending the tag to it
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="tagModel">The tag model to append</param>
        /// <returns>A rewritten url</returns>
        public static string RewriteUrlWithTag(IPublishedContent? node, TagModel? tagModel)
        {
            if (node == null)
            {
                return "#";
            }

            if (tagModel != null)
            {
                return RewriteUrlWithTag(node.Url(), tagModel.Text ?? string.Empty);
            }

            return node.Url();
        }

        /// <summary>
        /// Rewrites the URL of a node by appending the tag to it
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="tag">The tag to append</param>
        /// <param name="culture">Optional culture</param>
        /// <returns>A rewritten url</returns>
        public static string RewriteUrlWithTag(IPublishedContent node, ITag tag, string? culture = null)
        {
            return RewriteUrlWithTag(node.Url(culture: culture), tag.Text);
        }

        /// <summary>
        /// Rewrites the URL of a node by appending the tag to it 
        /// </summary>
        /// <param name="node">The root node (usually this is the BlogListing node)</param>
        /// <param name="year">The year number to render</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>A rewritten url in format /blog/archive/2025 </returns>
        public static string ReweiteBlogArchiveYear(IPublishedContent? node, int? year, string? culture = null)
        {
            if (node == null || year == null)
            {
                return "#";
            }

            if (year.HasValue)
            {
                return string.Format("{0}archive/{1}/", node.Url(culture: culture), year.Value.ToInvariantString());
            }
            else
            {
                return node.Url(culture);
            }
        }
    }
}
