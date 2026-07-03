using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Schema.NET;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using File = System.IO.File;

namespace Ph.BasePackage.ViewModels
{
    /// <summary>
    /// Gets the standard Site Settings - a derived class can extend this
    /// </summary>
    public class SiteSettingsBase : PublishedContentModel
    {
        private string? _twitterUsername;
        private static string? _logoPath;
        private List<Uri>? _socialLinksList = null;
        private Organization? _organization = null;

        public SiteSettingsBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        ///<summary>
        /// Site Name: The public facing brand or client name used for the site
        ///</summary>
        [Required]
        public virtual string SiteName => this.Value<string>("siteName", fallback: Fallback.ToDefaultValue, defaultValue: this.Name) ?? this.Name ?? string.Empty;

        #region Contact Details

        /// <summary>
        /// Gets the corporate organisation name. Defaults to site name if left blank.
        /// </summary>
        public virtual string OrganisationName
        {
            get
            {
                string? name = this.Value<string>("organisationName", fallback: Fallback.ToLanguage);

                if (string.IsNullOrEmpty(name))
                {
                    name = this.SiteName;
                }

                return name;
            }
        }

        /// <summary>
        /// Gets the main organisation URL. Defaults to the site URL if not set.
        /// </summary>
        public virtual string OrganisationUrl
        {
            get
            {
                string? url = this.Value<string>("organisationURL", fallback: Fallback.ToLanguage);

                if (string.IsNullOrEmpty(url))
                {
                    url = this.HomePage()?.Url(mode: UrlMode.Absolute);
                }

                return url ?? string.Empty;
            }
        }

        ///<summary>
        /// Gets the main contact email address
        ///</summary>
        public virtual string? Email => this.Value<string>("email", fallback: Fallback.ToLanguage);

        ///<summary>
        /// Gets the main contact telephone number
        ///</summary>
        public virtual string? Telephone => this.Value<string>("telephone", fallback: Fallback.ToLanguage);

        /// <summary>
        /// Gets the address model
        /// </summary>
        public AddressModel Address => new(this);

        #endregion Contact Details

        #region Link Sets

        /// <summary>
        /// Gets the footer links
        /// </summary>
        public virtual IEnumerable<Link> FooterLinks => this.Value<IEnumerable<Link>>("footerLinks", fallback: Fallback.ToLanguage) ?? [];

        #endregion Link Sets

        #region Twitter Settings

        ///<summary>
        /// Gets the Twitter username from the configured Twitter Page URL (without the @ prefix)
        ///</summary>
        public virtual string TwitterUsername
        {
            get
            {
                if (string.IsNullOrEmpty(_twitterUsername))
                {
                    string? twitterUrl = this.Value<string>("twitterPage");

                    if (!string.IsNullOrEmpty(twitterUrl) && Uri.TryCreate(twitterUrl, UriKind.Absolute, out Uri? twitterUri))
                    {
                        _twitterUsername = twitterUri.Segments.Last().Trim('/');
                    }
                }

                return _twitterUsername ?? string.Empty;
            }
        }

        /// <summary>
        /// Gets the Twitter username with the @ prefix
        /// </summary>
        public virtual string TwitterUsernameWithAtPrefix => this.HasTwitterUsername ? "@" + this.TwitterUsername : string.Empty;

        /// <summary>
        /// Gets whether a Twitter username has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(TwitterUsername), nameof(TwitterUsernameWithAtPrefix))]
        [JsonIgnore]
        public virtual bool HasTwitterUsername => !string.IsNullOrEmpty(this.TwitterUsername);

        #endregion Twitter Settings

        #region Analytics

        /// <summary>
        /// Gets the Google Site Verification code
        /// </summary>
        public virtual string? GoogleSiteVerification => this.Value<string>("googleSiteVerification");

        /// <summary>
        /// Gets the Production (live) Google Analytics Tag Manager ID eg. GTM-12345
        /// </summary>
        public virtual string? TagManagerId => this.Value<string>("tagManagerID");

        /// <summary>
        /// Gets whether the production Google Tag Manager ID has been entered for Production
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(TagManagerId))]
        [JsonIgnore]
        public virtual bool HasTagManagerId => !string.IsNullOrEmpty(this.TagManagerId);

        /// <summary>
        /// Gets the UAT (staging) Google Analytics Tag Manager ID eg. GTM-12345
        /// </summary>
        public virtual string? TagManagerIdUat => this.Value<string>("tagManagerIDUAT");

        /// <summary>
        /// Gets whether the Google Tag Manager ID has been entered for UAT
        /// </summary>
        [JsonIgnore]
        [MemberNotNullWhen(returnValue: true, nameof(TagManagerIdUat))]
        public virtual bool HasTagManagerIdUat => !string.IsNullOrEmpty(this.TagManagerIdUat);

        #endregion Analytics

        #region Data Consent

        /// <summary>
        /// Gets the default data consent message for use with checkboxes on forms. Replaces paragraphs with divs.
        /// </summary>
        public virtual IHtmlContent DataConsentMessage
        {
            get
            {
                string value = this.Value<string>("dataConsentMessage") ?? string.Empty;
                return new HtmlString(value.Replace("<p>", "<span>").Replace("</p>", "</span>"));
            }
        }

        #endregion Data Consent

        #region JsonLD

        /// <summary>
        /// Creates an Organisation with the logo parameters
        /// </summary>
        /// <param name="logoUrl">The relative path or full URL of the logo</param>
        /// <returns>http://schema.org/Organization</returns>
        public virtual Organization ToOrganization(HttpContext context, string? logoUrl = null)
        {
            return _organization ??= GetOrganizationDetails(context, ref logoUrl);

            Organization GetOrganizationDetails(HttpContext context, ref string? logoUrl)
            {
                logoUrl ??= this.Value<MediaWithCrops>("siteLogo")?.Url();

                return new Organization()
                {
                    Name = this.OrganisationName,
                    Email = this.Email ?? string.Empty,
                    Telephone = this.Telephone ?? string.Empty,
                    Url = new Uri(this.OrganisationUrl),
                    Logo = !string.IsNullOrEmpty(logoUrl) ? new Uri(logoUrl) : new Uri("about:blank"),
                    SameAs = GetSocialLinks()
                };
            }
        }

        protected virtual List<Uri> GetSocialLinks()
        {
            return _socialLinksList ??= GetAllSocialLinks();

            List<Uri> GetAllSocialLinks()
            {
                var contentConfig = StaticServiceProvider.Instance.GetRequiredService<IOptions<ContentConfig>>();

                List<Uri> links = new(contentConfig.Value.SocialLinkAliases.Length);

                foreach (var item in contentConfig.Value.SocialLinkAliases)
                {
                    var link = this.Value<string>(item);

                    if (!string.IsNullOrEmpty(link))
                    {
                        if (Uri.TryCreate(link, UriKind.Absolute, out var uri))
                        {
                            links.Add(uri);
                        }
                    }
                }

                return links;
            }
        }

        protected static string GetLogoPath(HttpContext context)
        {
            if (_logoPath == null)
            {
                var webHostEnvironment = StaticServiceProvider.Instance.GetRequiredService<IWebHostEnvironment>();

                var contentConfig = StaticServiceProvider.Instance.GetRequiredService<IOptions<ContentConfig>>();

                foreach (var path in contentConfig.Value.LogoPaths)
                {
                    if (File.Exists(webHostEnvironment.MapPathWebRoot("~" + path)))
                    {
                        _logoPath = path;
                    }
                }

                if (_logoPath != null && !_logoPath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    _logoPath = UriHelper.MakeAbsoluteUrl(_logoPath, context);
                }
            }

            return _logoPath ?? string.Empty;
        }
    }

    #endregion JsonLD
}
