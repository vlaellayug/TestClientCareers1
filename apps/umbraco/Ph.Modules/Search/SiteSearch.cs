using Examine;
using Microsoft.AspNetCore.Mvc.Rendering;
using Ph.BasePackage.Core;
using Ph.Examine.Searcher;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Search
{
    /// <summary>
    /// Represents the Examine site search
    /// </summary>
    public sealed class SiteSearch : StandardContentModelBase
    {
        public SiteSearch(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Get the heading text shown when there are no results
        /// </summary>
        public string NoResultsHeading => this.Value<string>("noResultsHeading") ?? "No Results";

        /// <summary>
        /// Gets the text shown when there are no results
        /// </summary>
        public IHtmlEncodedString NoResultsText => this.Value<IHtmlEncodedString>("noResultsText") ?? new HtmlEncodedString("No results found");

        /// <summary>
        /// Gets the search response from Examine
        /// </summary>
        [JsonIgnore]
        public ExamineSearchResults? SearchResponse { get; internal set; }

        /// <summary>
        /// Gets the results paginated
        /// </summary>
        [JsonIgnore]
        public Paging<SearchResult>? SearchResultsPaged { get; internal set; }

        /// <summary>
        /// Gets whether there are any results
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(SearchResultsPaged))]
        public bool HasSearchResults => this.HasSearchResponse && this.SearchResponse?.TotalResults > 0;

        /// <summary>
        /// Gets whether there is a search response
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(SearchResponse))]
        public bool HasSearchResponse => this.SearchResponse != null;

        /// <summary>
        /// Gets whether a search term was provided
        /// </summary>
        [JsonIgnore]
        public bool HasSearchTerm { get; internal set; }

        /// <summary>
        /// Gets the select list items for the sections filter
        /// </summary>
        [JsonIgnore]
        public SelectList? SectionsSelectList { get; internal set; }

        /// <summary>
        /// The culture behind this search
        /// </summary>
        public string? Culture { get; internal set; }
    }
}