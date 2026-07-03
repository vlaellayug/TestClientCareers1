using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Redirect
{
    public class Redirect : PublishedContentModel
    {
        public Redirect(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// The destination URL to redirect to.
        /// </summary>
        [Required]
        public Link? RedirectUrl => this.Value<Link>("redirectUrl");

        /// <summary>
        /// Whether the redirect is permanent (301) or temporary (302).
        /// </summary>
        public bool RedirectPermanent => this.Value<bool>("redirectPermanent");
    }
}
