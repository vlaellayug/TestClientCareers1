using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// Represents the Success Page for CV Submissions
    /// </summary>
    [PublishedModel("cvUploadForm")]
    public class CvUploadForm : StandardContentWithBlocksModelBase
    {
        public CvUploadForm(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public string? EmailTo => this.Value<string>("emailTo");

        public bool HasEmailTo => !string.IsNullOrEmpty(this.EmailTo);

        public string? EmailFrom => this.Value<string>("emailFrom");

        public bool HasEmailFrom => !string.IsNullOrEmpty(this.EmailFrom);

        public ApiContentSummary? SuccessPage => this.GetApiContentSummary("successPage");

        public bool HasSuccessPage => this.SuccessPage != null;
    }
}