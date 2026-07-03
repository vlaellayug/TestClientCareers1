using System.Text.Json.Serialization;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Controllers;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// Represents the root Job Board page
    /// </summary>
    public sealed class JobBoard : StandardContentWithBlocksModelBase
    {
        private IHtmlEncodedString? _noResultsMessage;

        public JobBoard(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the message returned when a job is closed
        /// </summary>
        public IHtmlEncodedString? ClosedMessage => this.Value<IHtmlEncodedString>("closedMessage");

        /// <summary>
        /// Gets the message returned when there are no results
        /// </summary>
        public IHtmlEncodedString? NoResultsMessage
        {
            get => _noResultsMessage ?? this.Value<IHtmlEncodedString>("noResultsMessage");
            set => _noResultsMessage = value;
        }

        /// <summary>
        /// Gets the job search response if a search has been made via the <see cref="JobBoardController"/>
        /// </summary>
        [JsonIgnore]
        public IJobSearchResponse<AzureJobResult> SearchResponse { get; internal set; } = EmptyJobSearchResponse.Instance;


        /// <summary>
        /// Gets the search lookups (set in the <see cref="JobBoardController"/> )
        /// </summary>
        [JsonIgnore]
        public JobSearchLookUps LookUps { get; internal set; } = JobSearchLookUps.Empty;

        /// <summary>
        /// Gets the job alert settings, if set
        /// </summary>
        public JobAlertSettings? JobAlertSettings => this.SiteSettings.FirstChild<JobAlertSettings>();

        /// <summary>
        /// Gets the root job board relative to the passed in content
        /// </summary>
        /// <param name="content">The current node</param>
        public static JobBoard? GetRootNode(IPublishedContent content)
        {
            return content.HomePage().FirstChild<JobBoard>();
        }
    }
}