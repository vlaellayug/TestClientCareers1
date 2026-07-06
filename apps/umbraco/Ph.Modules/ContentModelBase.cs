using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.ContentBlocks.Elements;
using Ph.Modules.Blocks.Elements;
using Ph.Modules.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.ModelsBuilder;

namespace Ph.Modules
{
    /// <summary>
    /// Represents a base class for models that inherit from Umbraco published content. Inherits from <see cref="PublishedContentModel"/>.
    /// </summary>
    public class ContentModelBase : PublishedContentModel
    {
        #region Private Backing Fields

        private string? _urlAbsolute;
        private bool? _doNotIndex;
        private bool? _hideFromSitemap;
        private bool? _hideFromNav;
        private bool? _squeezePage;
        private DateTime? _dateModified;
        private DateTime? _dateCreated;
        private string? _metaDescription;
        private IHtmlEncodedString? _heading;
        private string? _metaTitle;
        private string? _metaKeywords;

        protected readonly IPublishedValueFallback PublishedValueFallback;

        #endregion Private Backing Fields

        #region Constructors

        /// <summary>
        /// Builds a content model base using the passed in assigned content
        /// </summary>
        /// <param name="content">The published content on which to base this model</param>
        public ContentModelBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
            this.PublishedValueFallback = publishedValueFallback;
        }

        #endregion Constructors

        #region Properties

        /// <summary>
        /// Gets the date time this content was last modified
        /// </summary>
        [JsonIgnore]
        public virtual DateTime DateModified
        {
            get => _dateModified ?? this.UpdateDate;
            set => _dateModified = value;
        }

        /// <summary>
        /// Gets the date this content was initially created
        /// </summary>
        [JsonIgnore]
        public virtual DateTime DateCreated
        {
            get => _dateCreated ?? this.CreateDate;
            set => _dateCreated = value;
        }

        /// <summary>
        /// Gets the Heading text for this content. If it is not set returns the Name field instead
        /// </summary>
        /// <remarks>
        /// This is now HTML encoded string so we can easily swap to headings that contain HTML formattings
        /// </remarks>
        public virtual IHtmlEncodedString Heading
        {
            get => _heading ?? this.Value<HtmlEncodedString>("heading", fallback: Fallback.ToDefaultValue, defaultValue: new HtmlEncodedString(this.Name)) ?? new HtmlEncodedString(this.Name);
            set => _heading = value;
        }

        /// <summary>
        /// Gets the absolute URL of this content (including domain etc) and adjusts for Cloudflare
        /// </summary>
        /// <param name="culture">The optional culture</param>
        /// <param name="request">The current HTTP request</param>
        public virtual string UrlAbsolute(string? culture = null, HttpRequest? request = null)
        {
            _urlAbsolute = this.Url(culture: culture, mode: UrlMode.Absolute);

            if (request != null)
            {
                if (request.Scheme == "http" && request.IsForwardedSecureRequest())
                {
                    _urlAbsolute = _urlAbsolute.Replace("http://", "https://");
                }
            }

            return _urlAbsolute;
        }

        /// <summary>
        /// Gets the absolute URL of this content (including domain etc)
        /// </summary>
        public virtual void SetUrlAbsolute(string value) => _urlAbsolute = value;

        ///<summary>
        /// Gets whether this page should be indexed by search engines / site search
        ///</summary>
        public virtual bool DoNotIndex
        {
            get
            {
                _doNotIndex ??= this.Value<bool>("doNotIndex");
                return _doNotIndex.Value;
            }
            set => _doNotIndex = value;
        }

        ///<summary>
        /// Gets whether this page should be hidden from the sitemap
        ///</summary>
        public virtual bool HideFromSitemap
        {
            get
            {
                _hideFromSitemap ??= this.Value<bool>("hideFromSitemap");
                return _hideFromSitemap.Value;
            }
            set => _hideFromSitemap = value;
        }

        ///<summary>
        /// Gets whether this page is a "squeeze" landing page
        ///</summary>
        public virtual bool IsSqueezePage
        {
            get
            {
                _squeezePage ??= this.Value<bool>("squeezePage");
                return _squeezePage.Value;
            }
            set => _squeezePage = value;
        }

        ///<summary>
        /// Gets the meta description for the page
        ///</summary>
        public virtual string? MetaDescription
        {
            get => _metaDescription ?? this.Value<string>("metaDescription");
            set => _metaDescription = value;
        }

        ///<summary>
        /// Gets any meta keywords for the page
        ///</summary>
        public virtual string? MetaKeywords
        {
            get => _metaKeywords ?? this.Value<string>("metaKeywords");
            set => _metaKeywords = value;
        }

        /// <summary>
        /// Get whether the page has any meta keywords set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MetaKeywords))]
        [JsonIgnore]
        public virtual bool HasMetaKeywords => !string.IsNullOrEmpty(this.MetaKeywords);

        ///<summary>
        /// Gets or sets the meta title for the page
        ///</summary>
        public virtual string? MetaTitle
        {
            get => _metaTitle ?? this.Value<string>("metaTitle");
            set => _metaTitle = value;
        }

        /// <summary>
        /// Get whether the page has a meta title explicitly set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(MetaTitle))]
        [JsonIgnore]
        public bool HasMetaTitle => !string.IsNullOrEmpty(this.MetaTitle);

        ///<summary>
        /// Gets whether this page should be hidden from the navigation
        ///</summary>
        [ImplementPropertyType("umbracoNaviHide")]
        public virtual bool HideFromNavigation
        {
            get
            {
                _hideFromNav ??= this.Value<bool>("umbracoNaviHide");
                return _hideFromNav.Value;
            }
            set => _hideFromNav = value;
        }

        ///<summary>
        /// Gets any Additional URL(s) for this page
        ///</summary>
        [ImplementPropertyType("umbracoUrlAlias")]
        public virtual string? UrlAlias => this.Value<string>("umbracoUrlAlias");


        public IEnumerable<ScriptEmbed> EmbeddedScripts => this.ToElementsOf<ScriptEmbed>("embeddedScripts");

        #endregion Properties

        #region URL Methods

        /// <summary>
        /// Gets the absolute URI of this content
        /// </summary>
        /// <returns>The absolute URI</returns>
        /// <param name="culture">The current culture</param>
        public Uri GetAbsoluteUri(string? culture) => new Uri(this.UrlAbsolute(culture));

        /// <summary>
        /// Appends a URL fragment to the absolute URI of this content
        /// </summary>
        /// <param name="urlFragment">The fragment to append</param>
        /// <param name="culture">The current culture</param>
        /// <returns>An absolute URI with the fragment appended</returns>
        public Uri AppendFragmentToUri(string urlFragment, string? culture = null)
        {
            if (string.IsNullOrEmpty(urlFragment))
            {
                return this.GetAbsoluteUri(culture);
            }

            return new Uri(this.GetAbsoluteUri(culture), urlFragment.TrimStart('/'));
        }

        /// <summary>
        /// Appends a URL fragment to the absolute URL of this content
        /// </summary>
        /// <param name="urlFragment">The fragment to append</param>
        /// <param name="culture">The current culture</param>
        /// <returns>An absolute URL with the fragment appended</returns>
        public string AppendFragmentToUrl(string urlFragment, string? culture = null)
        {
            return this.AppendFragmentToUri(urlFragment, culture).ToString();
        }

        #endregion URL Methods

        #region Paging Methods

        /// <summary>
        /// Gets the children of this node of a given model as a paginated list
        /// </summary>
        /// <typeparam name="T">The type of the page to return</typeparam>
        /// <param name="currentPage">The current page number</param>
        /// <param name="pageSize">The number of items per page (defaults to 12)</param>
        /// <param name="hideFromNav">If true, only includes pages that are not hidden from menu. Default is false</param>
        /// <returns>A paginated list of child pages of type T</returns>
        public Paging<T> ChildrenPaged<T>(int currentPage, int pageSize = 12, bool hideFromNav = false) where T : class, IPublishedContent
        {
            var children = this.Children<T>() ?? Enumerable.Empty<T>();

            if (hideFromNav)
            {
                return children.Where(x => x.IsInMenu()).ToPagedList<T>(pageSize, currentPage);
            }
            else
            {
                return children.ToPagedList<T>(pageSize, currentPage);
            }
        }

        /// <summary>
        /// Gets the children of this node of a given model as a paginated list
        /// </summary>
        /// <typeparam name="T">The type of the page to return</typeparam>
        /// <param name="queryString">The current query string</param>
        /// <param name="pageSize">The number of items per page (defaults to 12)</param>
        /// <param name="hideFromNav">If true, only includes pages that are not hidden from menu. Default is false</param>
        /// <returns>A paginated list of child pages of type T</returns>
        public Paging<T> ChildrenPaged<T>(IQueryCollection queryString, int pageSize = 12, bool hideFromNav = false) where T : class, IPublishedContent
        {
            var children = this.Children<T>() ?? Enumerable.Empty<T>();

            if (hideFromNav)
            {
                return children.Where(x => x.IsInMenu()).ToPagedList<T>(pageSize, queryString);
            }
            else
            {
                return children.ToPagedList<T>(pageSize, queryString);
            }
        }

        /// <summary>
        /// Gets the descendants of this node of a given model as a paginated list
        /// </summary>
        /// <typeparam name="T">The type of the page to return</typeparam>
        /// <param name="currentPage">The current page number</param>
        /// <param name="pageSize">The number of items per page (defaults to 12)</param>
        /// <param name="hideFromNav">If true, only includes pages that are not hidden from menu. Default is false</param>
        /// <returns>A paginated list of child pages of type T</returns>param>
        /// <returns></returns>
        public Paging<T> DescendantsPaged<T>(int currentPage, int pageSize = 12, bool hideFromNav = false) where T : class, IPublishedContent
        {
            if (hideFromNav)
            {
                return this.Descendants<T>().Where(x => x.IsInMenu()).ToPagedList<T>(pageSize, currentPage);
            }
            else
            {
                return this.Descendants<T>().ToPagedList<T>(pageSize, currentPage);
            }
        }

        /// <summary>
        /// Gets the descendants of this node of a given model as a paginated list
        /// </summary>
        /// <typeparam name="T">The type of the page to return</typeparam>
        /// <param name="queryString">The current query string</param>
        /// <param name="pageSize">The number of items per page (defaults to 12)</param>
        /// <param name="hideFromNav">If true, only includes pages that are not hidden from menu. Default is false</param>
        /// <returns>A paginated list of child pages of type T</returns>
        public Paging<T> DescendantsPaged<T>(IQueryCollection queryString, int pageSize = 12, bool hideFromNav = false) where T : class, IPublishedContent
        {
            if (hideFromNav)
            {
                return this.Descendants<T>().Where(x => x.IsInMenu()).ToPagedList<T>(pageSize, queryString);
            }
            else
            {
                return this.Descendants<T>().ToPagedList<T>(pageSize, queryString);
            }
        }

        #endregion Paging Methods

        /// <summary>
        /// Gets the optional CSS class name to add to the body for this template
        /// </summary>
        [JsonIgnore]
        public virtual string? BodyCssClass { get; }

        public override string ToString() => $"{this.Name} [{this.ContentType.Alias}] ({this.Id})";

        /// <summary>
        /// Gets a key to uniquely identify this instance
        /// </summary>
        [JsonIgnore]
        public virtual string CacheKeyName => "Ph." + this.ContentType.Alias + "." + this.Id;
    }
}