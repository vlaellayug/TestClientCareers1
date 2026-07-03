using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// A group of links - can be used for groups of Featured Links
    /// </summary>
    [PublishedModel("itemLinkGroup")]
    public sealed class LinkGroup : ElementBase
    {
        public LinkGroup(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Heading = content.Value<string>(PhConstants.Content.Heading) ?? string.Empty;
        }

        /// <summary>
        /// Gets the link group heading
        /// </summary>
        [Required]
        public string Heading { get; private set; }

        /// <summary>
        /// Gets the links in the group. This can be an empty collection but never null.
        /// </summary>
        public IEnumerable<Link> Links => this.Value<IEnumerable<Link>>("links")?.Where(l => l.IsValid()) ?? [];
    }
}