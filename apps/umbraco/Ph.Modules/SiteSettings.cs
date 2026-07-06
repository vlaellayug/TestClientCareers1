using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.ViewModels;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Contracts.Services;
using Ph.ContentBlocks.ContentRepository;
using Ph.Modules.Blocks.ContentRepository;
using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Cookies;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules
{
    /// <summary>
    /// Contains the site wide settings
    /// </summary>
    public sealed class SiteSettings : SiteSettingsBase, IPopulatableContent
    {
        private const string JobBoardDocTypeAlias = "jobBoard";
        private readonly IPublishedValueFallback publishedValueFallback;
        private CookiePage? _cookiePage;
        private string? _siteLogo;
        private string? _siteFooterLogo;
        private string? _siteFooterLogo2;

        public SiteSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.publishedValueFallback = publishedValueFallback;
        }


        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var mediaFileManager = serviceProvider.GetRequiredService<MediaFileManager>();
            var media = this.Value<MediaWithCrops>("siteLogo");
            if (media?.Content != null)
            {
                _siteLogo = media.Content.GetSvgContent(mediaFileManager);
            }

            var footerMedia = this.Value<MediaWithCrops>("siteFooterLogo");
            if (footerMedia?.Content != null)
            {
                _siteFooterLogo = footerMedia.Content.GetSvgContent(mediaFileManager);
            }

            var footerMedia2 = this.Value<MediaWithCrops>("siteFooterLogo2");
            if (footerMedia2?.Content != null)
            {
                _siteFooterLogo2 = footerMedia2.Content.GetSvgContent(mediaFileManager);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Kept so it gets included in the generated frontend types.
        /// Populated at serialization time by <c>Ph.ContentApi.Services.PropertySerializationService</c>
        /// via <see cref="INavigationService"/>.
        /// </summary>
        public NavigationApiResponse? Navigation { get; set; }

        /// <summary>
        /// Gets the site logo as raw SVG content for inlining into HTML.
        /// Returns null if no logo is set, if the logo is not an SVG, or if MediaFileManager cannot be resolved.
        /// </summary>
        public string? SiteLogo => _siteLogo;

        /// <summary>
        /// Gets the site logo link
        /// </summary>
        public Link? SiteLogoLink => this.Value<Link>("siteLogoLink", fallback: Fallback.ToLanguage);

        /// <summary>
        /// Gets the site footer logo as raw SVG content for inlining into HTML.
        /// Returns null if no logo is set, if the logo is not an SVG, or if MediaFileManager cannot be resolved.
        /// </summary>
        public string? SiteFooterLogo => _siteFooterLogo;

        /// <summary>
        /// Gets the site footer logo 1 link. When blank, the footer logo renders without a link.
        /// </summary>
        public Link? SiteFooterLogo1Link => this.Value<Link>("siteFooterLogo1Link", fallback: Fallback.ToLanguage);

        /// <summary>
        /// Gets the site footer logo 2 (bottom right) as raw SVG content for inlining into HTML.
        /// Returns null if no logo is set, if the logo is not an SVG, or if MediaFileManager cannot be resolved.
        /// </summary>
        public string? SiteFooterLogo2 => _siteFooterLogo2;

        /// <summary>
        /// Gets the site footer logo 2 link
        /// </summary>
        public Link? SiteFooterLogo2Link => this.Value<Link>("siteFooterLogo2Link", fallback: Fallback.ToLanguage);

        public string SiteLogoAlignment => this.Value<string?>("siteLogoAlignment") ?? "left";

        /// <summary>
        /// Gets the site favicon as a media item
        /// </summary>
        public MediaWithCrops? Favicon => this.Value<MediaWithCrops>("favicon");

        /// <summary>
        /// Gets the raw URL of the SVG favicon.
        /// Returned as a string so the original file extension is preserved (no WebP conversion).
        /// </summary>
        public string? FaviconUrl => this.Value<MediaWithCrops>("favicon")?.Url();

        /// <summary>
        /// Gets the raw URL of the 32x32 .ico favicon used for the browser tab.
        /// Returned as a string so the original file extension is preserved (no WebP conversion).
        /// </summary>
        public string? FaviconIcoUrl => this.Value<MediaWithCrops>("faviconIco")?.Url();

        /// <summary>
        /// Gets the raw URL of the PNG apple touch icon used by iOS when the site is added to the home screen.
        /// Returned as a string so the original file extension is preserved (no WebP conversion).
        /// </summary>
        public string? AppleTouchIconUrl => this.Value<MediaWithCrops>("appleTouchIcon")?.Url();

        /// <summary>
        /// Gets any social page URLs
        /// </summary>
        public SocialLinks SocialLinks => new SocialLinks(this, this.publishedValueFallback);

        /// <summary>
        /// Gets the contact heading
        /// </summary>
        public string? ContactHeading => this.Value<string>("contactHeading");

        #region Links

        /// <summary>
        /// Gets a collection of featured content items. Each item is either a <see cref="LinkGroup"/> (a header with links)
        /// or a <see cref="FeaturedText"/> (a heading and text), distinguishable via the serialized <c>contentType</c>.
        /// </summary>
        public IEnumerable<ElementBase> FeaturedLinkGroups => this.Value<BlockListModel>("featuredLinkGroups")?.ToElementsOf<ElementBase>() ?? [];

        #endregion Links

        #region Pages

        /// <summary>
        /// Gets the top level navigation pages
        /// </summary>
        public IEnumerable<ApiContentSummary> TopNavigation => this.GetApiContentSummaries("topNavigation");

        /// <summary>
        /// Gets the CV upload page
        /// </summary>
        public ApiContentSummary? CvUploadPage => this.GetApiContentSummary("submitCVPage");

        /// <summary>
        /// Gets the root job board
        /// </summary>
        public ApiContentSummary? JobBoardRoot
        {
            get
            {
                var jobBoard = this.Parent?.FirstChild(JobBoardDocTypeAlias);
                return jobBoard != null ? new ApiContentSummary(jobBoard) : null;
            }
        }

        [JsonIgnore]
        public CookiePage? CookiePage => _cookiePage ??= this.Parent?.FirstChild<CookiePage>();

        /// <summary>
        /// Gets the heading for the cookie banner
        /// </summary>
        public string CookieBannerHeading => this.Value<string>("cookieBannerHeading", fallback: Fallback.ToLanguage) ?? "Cookie Preferences";

        ///<summary>
        /// Gets the content that will be displayed on the cookie banner bar
        ///</summary>
        public RichTextValue? CookieBannerContent => this.GetRichText("cookieBannerContent");

        public string? CookieBannerPageURL => this.CookiePage?.Url();

        /// <summary>
        /// Gets the footer message
        /// </summary>
        public IHtmlEncodedString FooterMessage
        {
            get
            {
                var message = this.Value<string>("footerMessage", fallback: Fallback.ToLanguage);

                if (string.IsNullOrEmpty(message))
                {
                    return new HtmlEncodedString("");
                }

                message = message.Replace("{{year}}", DateTime.Today.Year.ToString()).Replace("{{c}}", "&copy;");

                return new HtmlEncodedString(message);
            }
        }

        [Required]
        public string LayoutVersion => this.Value<string>("layoutVersion") ?? "";

        /// <summary>
        /// Gets the footer powered by re-usable link items under the content repository folder
        /// </summary>
        [Required]
        public FooterLinkItem? FooterPoweredBy => this.Value<FooterLinkItem>("footerPoweredBy");

        #endregion Pages

        #region Alert

        /// <summary>
        /// Gets the alert banner content
        /// </summary>
        public IHtmlEncodedString? AlertContent => this.Value<IHtmlEncodedString>("alertContent", fallback: Fallback.ToDefaultLanguage);

        /// <summary>
        /// Gets the alert banner link, if set
        /// </summary>
        public Link? AlertLink => this.Value<Link>("alertLink", fallback: Fallback.ToDefaultLanguage);

        /// <summary>
        /// Gets whether the alert banner has been enabled
        /// </summary>
        public bool AlertEnabled => this.Value<bool>("alertEnable");


        #endregion Alert

        public IEnumerable<ScriptEmbed> EmbeddedScripts => this.ToElementsOf<ScriptEmbed>("embeddedScripts");

        public MediaWithCrops? SocialShareImage => this.Value<MediaWithCrops>("socialShareImage");

        #region Rendering Options

        /// <summary>
        /// Gets whether header rendering is disabled. When true, the header should not be rendered.
        /// </summary>
        public bool DisableHeaderRendering => this.Value<bool>("disableHeaderRendering");

        /// <summary>
        /// Gets whether footer rendering is disabled. When true, the footer should not be rendered.
        /// </summary>
        public bool DisableFooterRendering => this.Value<bool>("disableFooterRendering");

        #endregion Rendering Options
    }
}
