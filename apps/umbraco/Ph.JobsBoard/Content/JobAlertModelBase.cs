using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// Base model for job alert content models
    /// </summary>
    public abstract class JobAlertModelBase : StandardContentModelBase
    {
        protected JobAlertModelBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the content shown when the action was successful
        /// </summary>
        public IHtmlEncodedString SuccessMessage => this.Value<IHtmlEncodedString>("successMessage", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("Success");

        /// <summary>
        /// Gets the content shown when the action failed
        /// </summary>
        public IHtmlEncodedString FailureMessage => this.Value<IHtmlEncodedString>("failureMessage", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("Failure");

        /// <summary>
        /// Gets whether the action was a success or not
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets the reason why the action failed
        /// </summary>
        public string? FailureReason { get; set; }

        /// <summary>
        /// Gets whether a failure reason has been set
        /// </summary>
        public bool HasFailureReason => !string.IsNullOrEmpty(this.FailureReason);
    }
}
