using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Extensions;
using Ph.JobsBoard.Search;
using Ph.Modules;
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
    /// Displays the latest jobs related to current page
    /// </summary>
    [PublishedModel("blockCategoryJobs")]
    public sealed class CategoryJobsBlock : IntroTextBlockBase, IPopulatableContent
    {
        private const string DEFAULT_VIEW_JOBS_LABEL = "View All Jobs";
        private const int DEFAULT_MAX_JOBS = 5;

        public CategoryJobsBlock(BlockListItemExtended block) : base(block)
        {
            ViewJobsLabel = block.Content.Value<string>("moreJobsLabel");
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
            var parent = umbracoContextAccessor.GetRequiredUmbracoContext()?.PublishedRequest?.PublishedContent;

            if (parent is JobCategoriesBase jobCategories)
            {
                AssociatedCategories = jobCategories.AssociatedCategories;
                AssociatedParentCategories = jobCategories.AssociatedParentCategories;
                MaxJobs = jobCategories.MaxJobs;

                CategoryType = parent switch
                {
                    Modules.Teams.Team => "team",
                    Modules.Locations.Location => "location",
                    _ => null
                };

                var criteria = jobCategories.ToJobSearchCriteria();
                criteria.PageSize = JobSearchCriteria.DEFAULT_PAGESIZE;

                var jobBoard = parent.HomePage().FirstChild<JobBoard>();
                ViewJobsUrl = $"{jobBoard?.Url() ?? "#"}{criteria.ToQueryString()}";
            }

            ViewJobsLabel = !string.IsNullOrEmpty(ViewJobsLabel) ? ViewJobsLabel : dict["View All Jobs"] ?? DEFAULT_VIEW_JOBS_LABEL;

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets any associated parent categories (eg. Countries)
        /// </summary>
        /// <returns></returns>
        public IEnumerable<string> AssociatedParentCategories { get; private set; } = [];

        /// <summary>
        /// The category name(s) associated with this page
        /// </summary>
        public IEnumerable<string> AssociatedCategories { get; private set; } = [];

        /// <summary>
        /// Gets the category type of the parent page ("team" or "location").
        /// </summary>
        public string? CategoryType { get; private set; }

        /// <summary>
        /// Gets the CTA label for the link to view more jobs
        /// </summary>
        public string? ViewJobsLabel { get; private set; }

        /// <summary>
        /// Gets the job board URL
        /// </summary>
        public string? ViewJobsUrl { get; private set; }

        /// <summary>
        /// Gets whether to show a message when there are no related jobs.
        /// By default this entire block is hidden when no jobs, but you can change that with this toggle to show a Heading and Text of your choosing instead.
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
        /// Maximum number of jobs to display. Populated from the parent page (teams/locations listing).
        /// </summary>
        public int MaxJobs { get; private set; } = DEFAULT_MAX_JOBS;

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
