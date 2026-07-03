using Ph.BasePackage.Models;
using System.Diagnostics.CodeAnalysis;
using Umbraco.Cms.Core.Models;

namespace Ph.Modules.Meta
{
    /// <summary>
    /// Represents page meta data shown in HEAD of document
    /// </summary>
    public class MetaData
    {
        /// <summary>
        /// Gets the original heading
        /// </summary>
        public string? Heading { get; set; }

        /// <summary>
        /// Gets the meta title
        /// </summary>
        public virtual string? MetaTitle { get; set; }

        /// <summary>
        /// Gets the canonical URL
        /// </summary>
        public virtual string CanonicalUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets the meta description summary
        /// </summary>
        public virtual string? MetaDescription { get; set; }

        /// <summary>
        /// Gets whether a meta description has been created
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MetaDescription))]
        public virtual bool HasMetaDescription => !string.IsNullOrWhiteSpace(MetaDescription);

        /// <summary>
        /// Gets the social share image - falls back to the mast or main image if not found
        /// </summary>
        public virtual MediaWithCrops? SocialShareImage { get; set; }

        /// <summary>
        /// Gets whether a social share image has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(SocialShareImage))]
        public bool HasSocialShareImage => SocialShareImage != null;

        /// <summary>
        /// Gets the type of twitter card to show, depending on whether the page has a main image
        /// </summary>
        public string TwitterCardType => HasSocialShareImage ? "summary_large_image" : "summary";

        /// <summary>
        /// Gets the end date for the content if one has been set
        /// </summary>
        public virtual DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets the date the page was created
        /// </summary>
        public DateTime? CreateDate { get; set; }

        /// <summary>
        /// Gets the date the page was last updated
        /// </summary>
        public DateTime? UpdateDate { get; set; }

        /// <summary>
        /// Gets the Open Graph type
        /// </summary>
        public string? OgType { get; set; }

        /// <summary>
        /// Gets the open graph locale (ie. culture)
        /// </summary>
        public string? OgLocale { get; set; }

        /// <summary>
        /// Gets whether an OG type has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(OgType))]
        public bool HasOgType => !string.IsNullOrEmpty(OgType);

        /// <summary>
        /// Gets the Open Graph section (typically the parent page)
        /// </summary>
        public string? OgSection { get; set; }

        /// <summary>
        /// Gets whether an OG Section has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(OgSection))]
        public bool HasOgSection => !string.IsNullOrEmpty(OgSection);

        /// <summary>
        /// Gets any keywords
        /// </summary>
        public string? MetaKeywords { get; set; }

        /// <summary>
        /// Gets whether any keywords have been set for the page
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MetaKeywords))]
        public bool HasMetaKeywords => !string.IsNullOrEmpty(this.MetaKeywords);

        /// <summary>
        /// Gets the Google Site verification code - only shown on homepage
        /// </summary>
        public string? GoogleSiteVerification { get; set; }

        /// <summary>
        /// Gets whether a Google Verification code has been set and this is the home page
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(GoogleSiteVerification))]
        public bool HasGoogleSiteVerification => !string.IsNullOrEmpty(GoogleSiteVerification);

        /// <summary>
        /// Gets whether the page should be hidden from indexing
        /// </summary>
        public bool? DoNotIndex { get; set; }

        /// <summary>
        /// Gets the Twitter username, if set
        /// </summary>
        public string? TwitterUsername { get; set; }

        /// <summary>
        /// Gets whether a Twitter username has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(TwitterUsername))]
        public bool HasTwitterUsername => !string.IsNullOrEmpty(TwitterUsername);

        /// <summary>
        /// Gets the site name
        /// </summary>
        public string SiteName { get; set; } = string.Empty;

        /// <summary>
        /// Gets the page identifier
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Geta any HREF Lang tags for the page
        /// </summary>
        public List<HrefLang>? HrefLangTags { get; set; }

        /// <summary>
        /// Gets whether there are any HREF Lang tags set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(HrefLangTags))]
        public bool HasHrefLangTags => HrefLangTags != null && HrefLangTags.Count != 0;
    }
}
