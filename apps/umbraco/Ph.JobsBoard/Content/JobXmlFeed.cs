using Microsoft.Extensions.DependencyInjection;
using Ph.ContentApi.Contracts;
using Ph.Modules.Extensions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Content
{
    /// <summary>
    /// Represents the properties for the Jobs XML Feed
    /// </summary>
    public sealed class JobXmlFeed : PublishedContentModel, IPopulatableContent
    {
        /// <summary>
        /// Fallback email set during <see cref="PopulateAsync"/>.
        /// </summary>
        private string FallbackEmail = string.Empty;

        public JobXmlFeed(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var siteService = serviceProvider.GetRequiredService<ISiteService>();

            this.FallbackEmail = siteService.GetSiteSettings().Email ?? "xml-feed@happydance.love"; // fallback email as required

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the default organisation name from Site Settings, used as a fallback
        /// </summary>
        public string OrganisationName => this.SiteSettings()?.OrganisationName ?? string.Empty;

        /// <summary>
        /// Gets the default Publisher URL from Site Settings, used as a fallback
        /// </summary>
        public string PublisherUrlDefault => this.SiteSettings()?.OrganisationUrl ?? this.Parent?.Url(mode: UrlMode.Absolute) ?? string.Empty;

        /// <summary>
        /// The publisher - falls back to <see cref="OrganisationName"/>
        /// </summary>
        public string Publisher => this.Value<string>("publisher", fallback: Fallback.ToDefaultValue, defaultValue: this.OrganisationName) ?? this.OrganisationName;

        /// <summary>
        /// The publisher URL - falls back to <see cref="PublisherUrlDefault"/>
        /// </summary>
        public string? PublisherUrl => this.Value<string>("publisherURL", fallback: Fallback.ToDefaultValue, defaultValue: this.PublisherUrlDefault) ?? this.PublisherUrlDefault;

        /// <summary>
        /// The Indeed Source - falls back to <see cref="OrganisationName"/>
        /// </summary>
        public string Source => this.Value<string>("indeedSource", fallback: Fallback.ToDefaultValue, defaultValue: this.OrganisationName) ?? this.OrganisationName;

        /// <summary>
        /// The company name for LinkedIn - falls back to <see cref="Publisher"/>
        /// </summary>
        public string Company => this.Value<string>("company", fallback: Fallback.ToDefaultValue, defaultValue: this.Publisher) ?? this.OrganisationName;

        /// <summary>
        /// The LinkedIn company ID
        /// </summary>
        /// <remarks>See https://www.linkedin.com/help/linkedin/answer/a415420/associate-your-linkedin-company-id-with-the-linkedin-job-board-faqs</remarks>
        public string? CompanyId => this.Value<string>("companyId");

        /// <summary>
        /// The email for Indeed (with fallback as required)
        /// </summary>
        public string IndeedEmail => this.Value<string>("indeedEmail", fallback: Fallback.ToDefaultValue, defaultValue: null) ?? this.Value<string>("posterEmail", fallback: Fallback.ToDefaultValue, defaultValue: null) ?? this.FallbackEmail;

        /// <summary>
        /// The email for LinkedIn (with fallback as required)
        /// </summary>
        public string PosterEmail => this.Value<string>("posterEmail", fallback: Fallback.ToDefaultValue, defaultValue: null) ?? this.Value<string>("indeedEmail", fallback: Fallback.ToDefaultValue, defaultValue: null) ?? this.FallbackEmail;

        /// <summary>
        /// Whether to split feed into multiple locations (one job per location)
        /// </summary>
        public bool MultiLocation => this.Value<bool>("multiLocation");


    }
}
