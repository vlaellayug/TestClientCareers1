using System.ComponentModel.DataAnnotations;
using Ph.Modules.Cookies;
using Umbraco.Cms.Core.Models.PublishedContent;

using Ph.ContentBlocks;
using Ph.ContentBlocks.Elements;

namespace Ph.Modules.Blocks.Elements
{
    public class ScriptEmbed : ElementBase
    {
        public ScriptEmbed(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.Description = content.Value<string>("description") ?? string.Empty;
            this.Script = content.Value<string>("script") ?? string.Empty;
            this.PagePosition = content.Value<string>("pagePosition") ?? string.Empty;

            var cookieCategory = content.Value<CookieCategory>("cookieClassification");
            this.CookieClassification = cookieCategory != null ? new CookieCategorySummary(cookieCategory) : null;

        }

        [Required]
        public string Description { get; set; }

        [Required]
        public string Script { get; set; }

        [Required]
        public CookieCategorySummary? CookieClassification { get; set; }

        [Required]
        public string PagePosition { get; set; }
    }
}
