using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blocks
{
    /// <summary>
    /// Displays jobs based on a search query
    /// </summary>
    [PublishedModel("blockDynamicJobs")]
    public sealed class DynamicJobsBlock : IntroTextBlockBase, IPopulatableContent
    {
        private const string DEFAULT_MORE_JOBS_LABEL = "View All Jobs";
        private const int DEFAULT_MAX_JOBS = 5;

        public DynamicJobsBlock(BlockListItemExtended block) : base(block)
        {
            QueryUrl = GetRelativePath(block.Content.Value<string>("queryURL") ?? string.Empty);
            var maxJobs = block.Content.Value<int>("maxJobs");
            MaxJobs = maxJobs > 0 ? maxJobs : DEFAULT_MAX_JOBS;
            MoreJobsLabel = block.Content.Value<string>("moreJobsLabel");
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
            var dict = dictionaryFactory.CreateDictionary();

            MoreJobsLabel = !string.IsNullOrEmpty(MoreJobsLabel) ? MoreJobsLabel : dict["View All Jobs"] ?? DEFAULT_MORE_JOBS_LABEL;

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the query URL for filtering jobs
        /// </summary>
        [Required]
        public string QueryUrl { get; private set; }

        /// <summary>
        /// Gets the maximum number of jobs to display
        /// </summary>
        public int MaxJobs { get; private set; }

        /// <summary>
        /// Gets the CTA label for the link to view more jobs
        /// </summary>
        public string? MoreJobsLabel { get; private set; }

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
        /// Gets the desktop background image, if present
        /// </summary>
        public MediaWithCrops? BackgroundImage { get; private set; }

        /// <summary>
        /// Gets the mobile background image, if present
        /// </summary>
        public MediaWithCrops? MobileBackgroundImage { get; private set; }

        /// <summary>
        /// Gets the invert text
        /// </summary>
        public bool InvertText { get; private set; }

        /// <summary>
        /// Gets the selected background color, if any
        /// </summary>
        public string? BackgroundColor { get; private set; }

        private static string GetRelativePath(string url)
        {
            if (string.IsNullOrEmpty(url))
                return string.Empty;

            if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                return uri.PathAndQuery;

            return url;
        }
    }
}