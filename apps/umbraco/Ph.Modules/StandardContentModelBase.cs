using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Modules.Extensions;
using Ph.Modules.Locations;
using Ph.Modules.Teams;
using Schema.NET;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a base class for models that have common standard properties (summary, image) and inherit from Umbraco content. See also <seealso cref="ContentModelBase"/>
    /// </summary>
    public class StandardContentModelBase : ContentModelBase
    {
        private Personalisation? _personalisation;
        private MediaWithCrops? _image;
        private IHtmlEncodedString? _summary;
        private MediaWithCrops? _mastImage;
        private string? _mastStrapline;
        private string? _mastVideoUrl;

        public StandardContentModelBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            _personalisation = null;
        }

        #region Image Properties

        /// <summary>
        /// Gets any image that has been assigned to this content.
        /// It will also check if there is a mast image and use this if no image set. You can then use this in Grid as alternative image.
        /// </summary>
        public virtual MediaWithCrops? Image
        {
            get => _image ?? this.Value<MediaWithCrops>(PhConstants.Content.Image, fallback: Fallback.ToLanguage) ?? this.MastImage;
            set => _image = value;
        }

        /// <summary>
        /// Gets whether there is a value for image property
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Image))]
        [JsonIgnore]
        public bool HasImage => this.Image != null && this.Image.Content != null;

        #endregion Image Properties

        #region Mast Properties

        /// <summary>
        /// Gets a reference to the mast image
        /// </summary>
        [Crop(CropSize.Square_576x576, CropDevice.Desktop)]
        [Crop(CropSize.Square_343x343, CropDevice.Mobile)]
        public virtual MediaWithCrops? MastImage
        {
            get => _mastImage ?? this.Value<MediaWithCrops>(PhConstants.Content.MastImage, fallback: Fallback.ToLanguage);
            set => _mastImage = value;
        }

        /// <summary>
        /// Gets whether a mast image has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MastImage))]
        [JsonIgnore]
        public virtual bool HasMastImage => this.MastImage != null && this.MastImage.Content != null;

        /// <summary>
        /// Gets any Mast Strapline text
        /// </summary>
        public string? MastStrapline
        {
            get => _mastStrapline ?? this.Value<string>(PhConstants.Content.MastStrapline);
            set => _mastStrapline = value;
        }

        /// <summary>
        /// Gets whether any mast strapline text has been entered
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MastStrapline))]
        [JsonIgnore]
        public bool HasMastStrapline => !string.IsNullOrEmpty(this.MastStrapline);

        /// <summary>
        /// Gets the URL of an externally hosted Mp4 video
        /// </summary>
        public string? MastVideoUrl
        {
            get => _mastVideoUrl ?? this.Value<string>("mastVideo");
            set => _mastVideoUrl = value;
        }

        /// <summary>
        /// Gets whether a mast video URL has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MastVideoUrl))]
        [JsonIgnore]
        public bool HasMastVideo => !string.IsNullOrEmpty(this.MastVideoUrl);

        /// <summary>
        /// The main call to action
        /// </summary>
        public EnhancedLink? PrimaryCta => this.Value<EnhancedLink>("primaryCta");

        /// <summary>
        /// A supporting call to action shown next to the primary
        /// </summary>
        public EnhancedLink? SecondaryCta => this.Value<EnhancedLink>("secondaryCta");

        /// <summary>
        /// Gets the mast background image, if present
        /// </summary>
        [Crop(CropSize.Mast_1440x800, CropDevice.Desktop)]
        [Crop(CropSize.Portrait_375x706, CropDevice.Mobile)]
        public MediaWithCrops? MastBackgroundImage => this.Value<MediaWithCrops>("mastBackgroundImage");

        /// <summary>
        /// Gets the mast background color (hex value)
        /// </summary>
        public string? MastBackgroundColor => this.Value<string>("mastBackgroundColor");

        /// <summary>
        /// Gets the selected mast padding size (default, lg, xl)
        /// </summary>
        public string? MastPadding => this.Value<string>(PhConstants.Content.MastPadding);

        /// <summary>
        /// Gets the mast mobile background image, if present
        /// </summary>
        public virtual MediaWithCrops? MastBackgroundMobileImage => this.Value<MediaWithCrops>("mastBackgroundMobileImage");

        /// <summary>
        /// Gets the mast background video, if present
        /// </summary>
        public string? MastBackgroundVideo => this.Value<MediaWithCrops>("mastBackgroundVideo")?.Url();

        /// <summary>
        /// Gets whether to show the overlay mask on the background image
        /// </summary>
        public bool ImageOverlayMask => this.Value<bool>("imageOverlayMask", fallback: Fallback.ToDefaultValue, defaultValue: false);

        /// <summary>
        /// Mast Overlay Gradient From Color
        /// </summary>
        public string? GradientFromColor => this.Value<string>("gradientFromColor");

        /// <summary>
        /// Mast Overlay Gradient to Color
        /// </summary>
        public string? GradientToColor => this.Value<string>("gradientToColor");

        /// <summary>
        /// Gets whether the mast should run in dark mode
        /// </summary>
        public bool DarkMode => this.Value<bool>(PhConstants.Content.DarkMode);

        /// <summary>
        /// Gets whether the mast should use the invert text layout
        /// </summary>
        public bool InvertText => this.Value<bool>("invertText");

        #endregion Mast Properties

        #region Content Properties

        /// <summary>
        /// Gets or sets the summary generated for this content
        /// </summary>
        /// <remarks>You should have a property called "summary" if you want a plain-text summary</remarks>
        public virtual IHtmlEncodedString? Summary
        {
            get
            {
                if (_summary != null)
                {
                    return _summary;
                }

                var val = this.Value(PhConstants.Content.Summary);

                if (val == null)
                {
                    val = EmptyHtmlEncodedString.Value;
                }
                else if (val is IHtmlEncodedString)
                {
                    val = val as IHtmlEncodedString;
                }
                else
                {
                    val = new HtmlEncodedString(val.ToString() ?? string.Empty);
                }

                return val as IHtmlEncodedString;
            }
            set
            {
                _summary = value;
            }
        }

        /// <summary>
        /// Gets whether there is a value in the summary field
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Summary))]
        [JsonIgnore]
        public virtual bool HasSummary => this.Summary != null && !string.IsNullOrEmpty(this.Summary.ToString());

        [Crop(CropSize.Share_1200x630, CropDevice.All)]
        public MediaWithCrops? SocialShareImage => this.Value<MediaWithCrops>("socialShareImage") ?? this.Image;

        #endregion Content Properties

        #region Personalisation

        /// <summary>
        /// Gets whether this page should be personalised, if configured
        /// </summary>
        [JsonIgnore]
        public bool Personalise => this.Value<bool>("personalise", fallback: Fallback.ToDefaultValue, defaultValue: false);

        /// <summary>
        /// Gets whether any data in the model has been personalised
        /// </summary>
        [JsonIgnore]
        public bool IsPersonalised { get; internal set; }

        /// <summary>
        /// Gets any data used for personalisation purposes
        /// </summary>
        [JsonIgnore]
        public Personalisation PersonalisedData
        {
            get
            {
                _personalisation ??= new Personalisation(this);
                return _personalisation;
            }
        }

        #endregion Personalisation

        #region JSON LD

        /// <summary>
        /// Converts to a derivative of a Creative Work that can be output as JSON LD
        /// </summary>
        /// <typeparam name="T">A model inherited from <see cref="CreativeWork"/></typeparam>
        /// <param name="person">The optional person</param>
        /// <param name="organisation">The optional organisation</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>A derivative of https://schema.org/CreativeWork</returns>
        public T ToJsonLd<T>(Person person, Organization organisation, HttpContext httpContext, string? culture = null) where T : CreativeWork, new()
        {
            var url = new Uri(this.Url(culture, UrlMode.Absolute));

            T article = new()
            {
                Headline = this.Heading.StripTags(),
                MainEntityOfPage = url,
                Url = url,
                DateCreated = this.DateCreated,
                DatePublished = this.DateModified,
                DateModified = this.DateModified,
            };

            if (this.HasImage)
            {
                article.Image = this.Image.ToImageObject(httpContext);
            }
            else if (this.HasMastImage)
            {
                article.Image = this.MastImage.ToImageObject(httpContext);
            }

            if (person != null)
            {
                article.Author = person;
            }

            if (this.HasSummary)
            {
                article.Description = this.Summary.ToString() ?? string.Empty;
            }

            if (this.HasMetaKeywords)
            {
                article.Keywords = this.MetaKeywords;
            }

            if (organisation != null)
            {
                article.Publisher = organisation;
            }

            return article;
        }

        #endregion JSON LD

        #region Personalisation Associations

        /// <summary>
        /// Gets any personalisation info from the content
        /// </summary>
        public class Personalisation
        {
            //private IEnumerable<int>? _teamIds, _locationIds;

            internal Personalisation(IPublishedContent content)
            {
                if (content != null)
                {
                    var teams = content.Value<IEnumerable<IPublishedContent>>("personalisedTeams");
                    var locations = content.Value<IEnumerable<IPublishedContent>>("personalisedLocations");

                    this.Teams = teams?.Cast<Team>().Select(x => new TeamSummary(x)) ?? [];
                    this.Locations = locations?.Cast<Location>().Select(x => new LocationSummary(x)) ?? [];
                    this.TeamIds = teams?.Select(x => x.Id) ?? [];
                    this.LocationIds = locations?.Select(x => x.Id) ?? [];
                }
                else
                {
                    this.Teams = [];
                    this.Locations = [];
                    this.TeamIds = [];
                    this.LocationIds = [];
                }

                //_teamIds = null;
                //_locationIds = null;
            }

            /// <summary>
            /// Gets the team pages associated with this content
            /// </summary>
            public IEnumerable<TeamSummary> Teams { get; private set; }

            /// <summary>
            /// Gets the location pages associated with this content
            /// </summary>
            public IEnumerable<LocationSummary> Locations { get; private set; }

            /// <summary>
            /// Gets the values of the Umbraco Team Ids associated with this content
            /// </summary>
            public IEnumerable<int> TeamIds { get; private set; }

            /// <summary>   
            /// Gets the values of the Umbraco Location Ids associated with this content
            /// </summary>
            public IEnumerable<int> LocationIds { get; private set; }
        }

        #endregion Personalisation Associations

        /// <summary>
        /// Gets the current site settings
        /// </summary>
        [JsonIgnore]
        public SiteSettings SiteSettings => this.SiteSettings();
    }
}