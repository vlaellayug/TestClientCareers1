using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.JobsBoard.Content;
using Ph.ContentBlocks;
using Ph.Modules.Blocks;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ph.JobsBoard.Blocks
{
    /// <summary>
    /// A block that contains the latest jobs
    /// </summary>
    [PublishedModel("blockLatestJobs")]
    public sealed class LatestJobsBlock : IntroTextBlockBase, IPopulatableContent
    {
        private const string DEFAULT_VIEW_JOBS_LABEL = "View All Jobs";
        private const int DEFAULT_MAX_JOBS = 5;

        public LatestJobsBlock(BlockListItemExtended block) : base(block)
        {
            ViewJobsLabel = block.Content.Value<string>("moreJobsLabel");
            var maxJobs = block.Content.Value<int>("maxJobs");
            MaxJobs = maxJobs > 0 ? maxJobs : DEFAULT_MAX_JOBS;
            ShowMessageWhenNoJobs = block.Content.Value<bool>("showMessage");
            NoJobsHeading = block.Content.Value<IHtmlEncodedString>("noJobsHeading") ?? EmptyHtmlEncodedString.Value;
            NoJobsText = block.Content.GetRichText("noJobsText");
            BackgroundImage = block.Content.Value<MediaWithCrops>(PhConstants.Content.BackgroundImage);
            InvertText = block.Content.Value<bool>("invertText");
            MobileBackgroundImage = block.Content.Value<MediaWithCrops>(PhConstants.Content.MobileBackgroundImage);
            BackgroundColor = block.Content.Value<string>(PhConstants.Content.BackgroundColor);
        }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var dictionaryFactory = serviceProvider.GetRequiredService<ICultureDictionaryFactory>();
            var umbracoContextAccessor = serviceProvider.GetRequiredService<IUmbracoContextAccessor>();
            var dict = dictionaryFactory.CreateDictionary();

            var currentPage = umbracoContextAccessor.GetRequiredUmbracoContext()?.PublishedRequest?.PublishedContent;
            var jobBoard = currentPage?.HomePage().FirstChild<JobBoard>();
            ViewJobsUrl = jobBoard?.Url() ?? "#";
            ViewJobsLabel = !string.IsNullOrEmpty(ViewJobsLabel) ? ViewJobsLabel : dict["View All Jobs"] ?? DEFAULT_VIEW_JOBS_LABEL;

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the maximum number of jobs to display
        /// </summary>
        [Required]
        public int MaxJobs { get; private set; }

        /// <summary>
        /// Gets the URL to view all jobs
        /// </summary>
        public string ViewJobsUrl { get; private set; } = "#";

        /// <summary>
        /// Gets the CTA label for the link to view more jobs
        /// </summary>
        public string? ViewJobsLabel { get; private set; }

        /// <summary>
        /// Gets whether to show a message when there are no jobs
        /// </summary>
        public bool ShowMessageWhenNoJobs { get; private set; }

        /// <summary>
        /// Gets the heading to display when there are no jobs
        /// </summary>
        public IHtmlEncodedString NoJobsHeading { get; private set; } = EmptyHtmlEncodedString.Value;

        /// <summary>
        /// Gets the text to display when there are no jobs
        /// </summary>
        public RichTextValue? NoJobsText { get; private set; }

        /// <summary>
        /// Gets the invert text option
        /// </summary>
        public bool InvertText { get; private set; }

        /// <summary>
        /// Gets the desktop background image, if present
        /// </summary>
        public MediaWithCrops? BackgroundImage { get; private set; }

        /// <summary>
        /// Gets the mobile background image, if present
        /// </summary>
        public MediaWithCrops? MobileBackgroundImage { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }
    }
}
