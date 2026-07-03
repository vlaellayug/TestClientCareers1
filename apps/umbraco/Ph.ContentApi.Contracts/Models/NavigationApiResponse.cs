using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Strings;

namespace Ph.ContentApi.Contracts.Models
{
    [SwaggerSchema]
    public class NavigationApiResponse
    {
        public Dictionary<string, Locale> Locales { get; set; } = [];
    }

    [SwaggerSchema]
    public class Locale
    {
        public bool IsDefault { get; set; } = false;

        public string Label { get; set; } = string.Empty;

        public string IsoCode { get; set; } = string.Empty;

        public string DefaultPath { get; set; } = string.Empty;

        public string HeaderNavText { get; set; } = string.Empty;

        public MediaWithCrops? HeaderImage { get; set; }

        public IEnumerable<NavigationItem> Navigation { get; set; } = [];

        public ConversationalNavigationSettings? ConversationalNavigationSettings { get; set; }
    }

    public class ConversationalNavigationSettings
    {
        public IEnumerable<MastPrompt> MastPrompts { get; set; } = [];

        public PageNotFoundLinks? PageNotFoundLinks { get; set; }
    }

    public class MastPrompt
    {
        public IHtmlEncodedString? Heading { get; set; }

        public MediaWithCrops? Image { get; set; }

        public string? BackgroundVideoURL { get; set; }

        public Link? Link { get; set; }

        public NavigationChild? PromptLink { get; set; }

        public string? Text { get; set; }
    }

    public class PageNotFoundLinks
    {
        public PageNotFoundLinkItem? HomePageLink { get; set; }
        public PageNotFoundLinkItem? SitemapLink { get; set; }
        public PageNotFoundLinkItem? JobBoardLink { get; set; }
        public PageNotFoundLinkItem? SiteSearchLink { get; set; }
    }

    public class PageNotFoundLinkItem
    {
        public Guid? Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;
    }

    public class NavigationLinkItem
    {
        public string Title { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;

        public string Target { get; set; } = string.Empty;
    }

    public class NavigationItem
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;

        public IEnumerable<NavigationChild> Children { get; set; } = [];
    }

    public class NavigationChild
    {
        public Guid? Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;
    }
}
