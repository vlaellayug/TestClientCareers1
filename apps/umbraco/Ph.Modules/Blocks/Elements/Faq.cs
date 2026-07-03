using System.ComponentModel.DataAnnotations;
using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks.Elements
{
    /// <summary>
    /// An individual FAQ question and answer
    /// </summary>
    [PublishedModel("itemFAQ")]
    public sealed class Faq : ElementBase
    {
        public Faq(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            Question = content.Value<string>("question") ?? string.Empty;
            Answer = content.Value<IHtmlEncodedString>("answer") ?? EmptyHtmlEncodedString.Value;
        }

        /// <summary>
        /// Gets the question
        /// </summary>
        [Required]
        public string Question { get; private set; }

        /// <summary>
        /// Gets the answer rich-text
        /// </summary>
        [Required]
        public IHtmlEncodedString Answer { get; private set; }
    }
}