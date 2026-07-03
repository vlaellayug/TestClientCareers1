using System.ComponentModel.DataAnnotations;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// The saved jobs page
    /// </summary>
    public sealed class JobSaved : StandardContentWithBlocksModelBase, IHasBodyText
    {
        public JobSaved(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content (intro text)
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        /// <summary>
        /// Gets the content displayed when there are no saved jobs to show
        /// </summary>
        [Required]
        public IHtmlEncodedString NoSavedText => this.Value<IHtmlEncodedString>("noSavedText") ?? new HtmlEncodedString("<p>There are no saved jobs</p>");
    }
}