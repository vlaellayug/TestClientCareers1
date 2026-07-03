using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// The job alerts subscribe page model
    /// </summary>
    public sealed class JobAlertSubscribe : JobAlertModelBase
    {
        public JobAlertSubscribe(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }
    }
}