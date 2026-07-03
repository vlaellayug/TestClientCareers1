using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.Modules.Home;
using Ph.Modules.Language;
using System.Text;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Meta
{
    /// <summary>
    /// Service for generating metadata
    /// </summary>
    /// <remarks>
    /// https://blog.spotibo.com/meta-description-length/
    /// https://support.google.com/webmasters/answer/35624
    /// https://yoast.com/meta-descriptions/
    /// </remarks>
    public sealed class UmbracoMetaDataService : IMetaDataService
    {
        private readonly ILanguageSettings languageSettings;
        private readonly IHttpContextAccessor httpContextAccessor;

        public UmbracoMetaDataService(ILanguageSettings languageSettings, IHttpContextAccessor httpContextAccessor)
        {
            this.languageSettings = languageSettings ?? throw new ArgumentNullException(nameof(languageSettings));
            this.httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        /// <summary>
        /// Generates the browser page title
        /// </summary>
        /// <param name="pageName">The page name</param>
        /// <param name="title">The title (if set)</param>
        /// <param name="heading">The heading (if set)</param>
        /// <param name="siteName">The site name</param>
        /// <param name="mastStrapline">The site mast strapline (if set)</param>
        /// <returns>The title</returns>
        public string GenerateTitle(string? pageName, string? title, string? heading, string? siteName, string? mastStrapline)
        {
            string metaTitle;

            if (!string.IsNullOrWhiteSpace(title))
            {
                metaTitle = title;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(heading))
                {
                    metaTitle = heading.StripHtml();
                }
                else
                {
                    metaTitle = pageName ?? string.Empty;
                }
            }

            if (!string.IsNullOrWhiteSpace(mastStrapline) && (metaTitle + mastStrapline).Length < 70)
            {
                metaTitle += " - " + mastStrapline.StripHtml();
            }

            if (!string.IsNullOrEmpty(siteName))
            {
                metaTitle = string.Format("{0} | {1}", metaTitle, siteName);
            }

            return metaTitle ?? string.Empty;
        }

        /// <summary>
        /// Generates the meta description
        /// </summary>
        /// <param name="metaDescription">The description (if set)</param>
        /// <param name="summary">The summary text (if set)</param>
        /// <param name="bodyText">The body text (if set)</param>
        /// <param name="mastStrapline">The mast strapline (if set)</param>
        /// <returns>A short description</returns>
        public string GenerateDescription(string? metaDescription, string? summary, string? bodyText, string? mastStrapline)
        {
            if (!string.IsNullOrWhiteSpace(metaDescription))
            {
                return metaDescription;
            }

            if (!string.IsNullOrWhiteSpace(summary))
            {
                return SummaryHelper.GetSummaryFromHtmlAsPlainText(summary, 250).ToString() ?? string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(bodyText))
            {
                return SummaryHelper.GetSummaryFromHtmlAsPlainText(SummaryHelper.GetFirstParagraphFromHtml(new HtmlString(bodyText)), 250) ?? string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(mastStrapline))
            {
                return mastStrapline;
            }

            return string.Empty;
        }

        public string GenerateUrl(string baseUrl)
        {
            if (httpContextAccessor.HttpContext != null)
            {
                var uri = new Uri(baseUrl);

                if(uri != null)
                {
                    var hostUrl = uri.Scheme + "://" + uri.Host;
                    hostUrl += uri.AbsolutePath.Replace("/", " › ");

                    return hostUrl;
                }
            }

            return baseUrl;
        }

        public MetaData GetUmbracoMetaDataFor(StandardContentModelBase content, HttpRequest request, string? culture, IEnumerable<string>? allowedQueryParams = null)
        {
            var settings = content.SiteSettings;

            var metaData = new MetaData();

            if (string.IsNullOrEmpty(metaData.Id))
            {
                metaData.Id = content.Id.ToString();
            }

            if (string.IsNullOrEmpty(metaData.Heading))
            {
                metaData.Heading = content.Heading.StripTags();
            }

            if (string.IsNullOrEmpty(metaData.GoogleSiteVerification) && content is HomePage)
            {
                metaData.GoogleSiteVerification = settings.GoogleSiteVerification;
            }

            if (string.IsNullOrEmpty(metaData.MetaKeywords))
            {
                metaData.MetaKeywords = content.MetaKeywords;
            }

            if (string.IsNullOrEmpty(metaData.TwitterUsername))
            {
                metaData.TwitterUsername = settings.TwitterUsernameWithAtPrefix;
            }

            if (string.IsNullOrEmpty(metaData.SiteName))
            {
                metaData.SiteName = settings.SiteName;
            }

            metaData.DoNotIndex ??= content.DoNotIndex;

            metaData.CreateDate ??= content.CreateDate;

            metaData.UpdateDate ??= content.UpdateDate;

            if (string.IsNullOrEmpty(metaData.OgSection) && content.Level > 1)
            {
                metaData.OgSection = content.Parent?.Name;
            }

            if (string.IsNullOrEmpty(metaData.OgType))
            {
                if (content is Blog.BlogPost)
                {
                    metaData.OgType = "article";
                }
                else if (content is HomePage)
                {
                    metaData.OgType = "website";
                }
            }

            if (string.IsNullOrEmpty(metaData.OgLocale))
            {
                culture ??= Thread.CurrentThread.CurrentCulture.Name;

                metaData.OgLocale = culture.Replace('-', '_');
            }

            if (string.IsNullOrEmpty(metaData.MetaDescription))
            {
                string? bodyText = content is IHasBodyText hasBodyText ? hasBodyText.BodyText?.Markup.ToString() : null;
                metaData.MetaDescription = GenerateDescription(content.MetaDescription, content.Summary?.ToString(), bodyText, content.MastStrapline);
            }

            if (metaData.SocialShareImage == null)
            {
                if (content.HasValue("socialShareImage"))
                {
                    metaData.SocialShareImage = content.Value<MediaWithCrops>("socialShareImage");
                }

                metaData.SocialShareImage ??= content.Image;
            }

            if (metaData.EndDate == null)
            {
                if (content.HasValue(PhConstants.Content.EndDate))
                {
                    var endDate = content.Value(PhConstants.Content.EndDate, fallback: Fallback.ToDefaultValue, defaultValue: DateTime.MinValue);

                    if (endDate != default && endDate > DateTime.MinValue)
                    {
                        metaData.EndDate = endDate;
                    }
                }
            }

            if (string.IsNullOrEmpty(metaData.MetaTitle))
            {
                string? title = content.MetaTitle;

                var pageMetaTitle = new StringBuilder();

                pageMetaTitle.Append(GenerateTitle(content.Name, title, content.Heading.StripTags(), settings.SiteName, content.MastStrapline));

                if (request.Query.TryGetValue("page", out var value))
                {
                    if (int.TryParse(value, out var page) && page > 1)
                    {
                        pageMetaTitle.AppendFormat(" - Page {0}", page);
                    }
                }

                title = pageMetaTitle.ToString();

                metaData.MetaTitle = title;
            }

            if (string.IsNullOrEmpty(metaData.CanonicalUrl))
            {
                metaData.CanonicalUrl = content.Url(culture: culture, mode: UrlMode.Absolute);

                var qs = request.Query;

                if (qs != null && qs.Count > 0)
                {
                    string? queryString;

                    if (allowedQueryParams != null && allowedQueryParams.Any())
                    {
                        var dict = QueryHelpers.ParseQuery(request.QueryString.Value);

                        dict.RemoveAll(x => !allowedQueryParams.Contains(x.Key));

                        if (dict.Count > 0)
                        {
                            queryString = dict.ToQueryString();

                            if (!string.IsNullOrEmpty(queryString))
                            {
                                metaData.CanonicalUrl += queryString;
                            }
                        }
                    }
                }
            }

            if (metaData.HrefLangTags == null && content.Cultures != null && content.Cultures.Any())
            {
                metaData.HrefLangTags = new List<HrefLang>(content.Cultures.Count);

                foreach (var cult in content.Cultures)
                {
                    string url = content.Url(culture: cult.Key, mode: UrlMode.Absolute);

                    if (!string.IsNullOrEmpty(url) && url != "#")
                    {
                        if (cult.Key.InvariantEquals(languageSettings.DefaultCulture))
                        {
                            metaData.HrefLangTags.Add(new HrefLang()
                            {
                                Culture = cult.Key,
                                Url = url,
                                IsDefault = true
                            });
                        }
                        else
                        {
                            metaData.HrefLangTags.Add(new HrefLang()
                            {
                                Culture = cult.Key,
                                Url = url,
                                IsDefault = false
                            });
                        }
                    }
                }
            }

            return metaData;
        }
    }
}
