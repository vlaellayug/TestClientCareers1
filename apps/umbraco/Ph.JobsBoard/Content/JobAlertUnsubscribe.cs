using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// The job alerts unsubscribe page model
    /// </summary>
    public sealed class JobAlertUnsubscribe : JobAlertModelBase
    {
        public JobAlertUnsubscribe(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// True when click "unsubscribe" button
        /// </summary>
        public bool Confirmed { get; set; }

        /// <summary>
        /// Gets the intro content
        /// </summary>
        public IHtmlEncodedString? IntroText => this.Value<IHtmlEncodedString>("introText");
    }
}