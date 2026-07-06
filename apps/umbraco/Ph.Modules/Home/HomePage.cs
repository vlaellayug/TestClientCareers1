using System.ComponentModel.DataAnnotations;
using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Home
{
    /// <summary>
    /// Represents the properties of the home page of the site
    /// </summary>
    [PublishedModel("home")]
    public sealed class HomePage : StandardContentWithBlocksModelBase
    {
        public HomePage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the mast prompts
        /// </summary>
        public IEnumerable<Prompt> MastPrompts => this.ToElementsOf<Prompt>("mastPrompts");

        /// <summary>
        /// Gets the masts selected layout version
        /// </summary>
        [Required]
        public string LayoutVersion => this.Value<string>("layoutVersion") ?? "";
    }
}