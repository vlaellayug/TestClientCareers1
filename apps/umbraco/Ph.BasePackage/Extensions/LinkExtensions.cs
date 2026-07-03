using Umbraco.Cms.Core.Models;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions to the Umbraco <see cref="Link"/> model
    /// </summary>
    public static class LinkExtensions
    {
        /// <summary>
        /// Determines if a link is valid (not null, has a URL and the URL isn't just a #)
        /// </summary>
        /// <param name="link">The link to check</param>
        /// <returns>True if the link is valid; otherwise false</returns>
        public static bool IsValid(this Link? link) => link != null && !string.IsNullOrEmpty(link.Url) && link.Url != "#";
    }
}
