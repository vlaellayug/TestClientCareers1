using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Examine;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.Jobs.Contracts;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.NotFound
{
    /// <summary>
    /// Represents the 404 Not Found page
    /// </summary>
    public sealed class PageNotFound : StandardContentModelBase, IPopulatableContent, IHasBodyText
    {
        private const string JobBoardDocTypeAlias = "jobBoard";

        public PageNotFound(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        [JsonIgnore]
        public ISiteService? Site { get; set; }

        [JsonIgnore]
        public IEnumerable<SearchResult> RelatedSearchResults { get; set; } = [];

        [MemberNotNullWhen(returnValue: true, nameof(RelatedSearchResults))]
        [JsonIgnore]
        public bool HasRelatedSearchResults => this.RelatedSearchResults != null && this.RelatedSearchResults.Any();

        [JsonIgnore]
        public IEnumerable<AzureJobResult>? RelatedJobs { get; set; }

        [MemberNotNullWhen(returnValue: true, nameof(RelatedJobs))]
        [JsonIgnore]
        public bool HasRelatedJobs => this.RelatedJobs != null && this.RelatedJobs.Any();

        public IHtmlEncodedString AlsoTryText => this.Value<IHtmlEncodedString>("alsoTry") ?? EmptyHtmlEncodedString.Value;

        public IHtmlEncodedString DidYouMeanText => this.Value<IHtmlEncodedString>("didYouMean") ?? EmptyHtmlEncodedString.Value;

        public IHtmlEncodedString SuggestedJobsText => this.Value<IHtmlEncodedString>("suggestedJobs") ?? EmptyHtmlEncodedString.Value;

        public IEnumerable<NavigationLinkItem> AlsoTryLinks { get; set; } = [];

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();

            AlsoTryLinks = new[]
            {
                ToNavLink(siteService.GetHomePage().FirstChild(JobBoardDocTypeAlias)),
                ToNavLink(siteService.GetSiteMapPage()),
                ToNavLink(siteService.GetSiteSearchPage()),
                ToNavLink(siteService.GetHomePage())
            }.OfType<NavigationLinkItem>();

            return Task.CompletedTask;
        }

        public static NavigationLinkItem? ToNavLink(IPublishedContent? content)
        {
            if (content == null)
                return null;

            return new NavigationLinkItem
            {
                Path = content.Url(),
                Title = content.Name
            };
        }
    }
}
