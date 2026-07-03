using System.Globalization;
using System.Net.Mail;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Email;
using Ph.BasePackage.Extensions;
using Ph.JobAlerts.Models;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// This is the default service for building email content for job alerts. It uses data stored in Umbraco.
    /// </summary>
    /// <remarks>
    /// This relies on configuration with Umbraco site settings
    /// </remarks>
    public sealed class AlertEmailBuilderService : IEmailBuilderService
    {
        private readonly ISiteService siteService;
        private readonly IJobBoardSiteService jobBoardSiteService;
        private readonly JobAlertSettings settingsPage;
        private readonly IServiceProvider serviceProvider;
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly IVariationContextAccessor variationContextAccessor;
        private readonly IScopeProvider scopeProvider;
        private readonly ILanguageRepository languageRepository;
        private MailAddress? fromEmailAddress;
        private readonly string? referrerQueryString;
        private readonly IOptions<JobAlertConfig> config;

        public const string PlaceholderNumJobs = "{{numJobs}}";

        public const string PlaceholderJobsList = "{{jobsList}}";

        public const string PlaceholderUnsubscribeLink = "{{unsubscribeLink}}";

        public const string PlaceholderConfirmLink = "{{confirmLink}}";

        public const string PlaceholderExpiryDate = "{{expiryDate}}";

        public const string PlaceholderResubscribeLink = "{{resubscribeLink}}";

        public AlertEmailBuilderService(ISiteService siteService, IJobBoardSiteService jobBoardSiteService, IServiceProvider serviceProvider, IUmbracoContextFactory umbracoContextFactory, IVariationContextAccessor variationContextAccessor, IScopeProvider scopeProvider, ILanguageRepository languageRepository, IOptions<JobAlertConfig> config)
        {
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.jobBoardSiteService = jobBoardSiteService ?? throw new ArgumentNullException(nameof(jobBoardSiteService));
            this.settingsPage = siteService.GetJobAlertSettings() ?? throw new InvalidOperationException("The job alert settings have not been configured");
            this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            this.umbracoContextFactory = umbracoContextFactory;
            this.variationContextAccessor = variationContextAccessor;
            this.scopeProvider = scopeProvider;
            this.languageRepository = languageRepository;
            this.config = config;

            var referrers = this.settingsPage.Referrers;

            if (referrers.Count > 0)
            {
                referrerQueryString = QueryString.Create(referrers).Value;
            }
        }

        /// <inheritdoc />
        public string GenerateAlertEmailContentFor(Uri baseUrl, IJobAlert alert)
        {
            variationContextAccessor.VariationContext = new VariationContext(alert.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            string emailTemplate = this.settingsPage.Value<IHtmlEncodedString>("jobAlertEmail", alert.Culture, fallback: Fallback.ToLanguage)?.ToString() ?? string.Empty;

            return GenerateAlertEmailContentFor(alert, emailTemplate, baseUrl, config.Value.ExpiryMonths);
        }

        /// <summary>
        /// Generates the email body for a given alert
        /// </summary>
        /// <param name="alert">The alert</param>
        /// <param name="emailTemplate">The email template</param>
        /// <param name="baseUrl">The base URI for the site</param>
        /// <param name="expiryMonths">The number of months old an email has to be before it expires</param>
        /// <returns>The email content</returns>
        public string GenerateAlertEmailContentFor(IJobAlert alert, string emailTemplate, Uri baseUrl, int expiryMonths)
        {
            if (alert == null)
            {
                return "Could not generate a job alert as the alert object was null.";
            }

            // Resolve a FRESH IEmailBuilder per call. The builder accumulates mutable state in a StringBuilder;
            // when the cycle's drain phase runs alerts in parallel, two workers calling into a single shared
            // builder will interleave their writes and produce one email containing both subscriptions' content.
            // (See https://github.com/HappydanceDev/Base-Backend issue if any — discovered via dan.booth@happydance.love
            // receiving doubled-up emails during local Papercut testing.)
            var builder = serviceProvider.GetRequiredService<IEmailBuilder>();

            if (string.IsNullOrWhiteSpace(emailTemplate))
            {
                emailTemplate = GetFallbackAlertTemplate();
            }

            string unsubscribeLink = this.GetUnsubscribeLinkFor(baseUrl, alert);

            emailTemplate = emailTemplate.Replace(PlaceholderNumJobs, alert.Jobs.Count().ToString());

            var jobsList = BuildJobAlertsList(alert, this.referrerQueryString);

            emailTemplate = emailTemplate.Replace(PlaceholderJobsList, jobsList);

            emailTemplate = emailTemplate.Replace(PlaceholderUnsubscribeLink, unsubscribeLink);

            builder.AddText(emailTemplate, false);

            if (IsNearingExpirationDate(alert, expiryMonths, 7))
            {
                var expiryDate = alert.CreateDate.AddMonths(expiryMonths);

                string expiryMessage = this.settingsPage.Value<IHtmlEncodedString>("jobAlertExpiryMessage", alert.Culture, fallback: Fallback.ToLanguage)?.ToString() ?? string.Empty;

                string resubscribeLink = GetResubscribeLinkFor(baseUrl, alert);

                string expiryDateString = !string.IsNullOrEmpty(alert.Culture) ?  expiryDate.ToString("D", new CultureInfo(alert.Culture)) : expiryDate.ToString("D");

                expiryMessage = expiryMessage.Replace(PlaceholderResubscribeLink, resubscribeLink).Replace(PlaceholderExpiryDate, expiryDateString);

                builder.AddText(expiryMessage, false);
            }

            //builder.AddImage(baseUrl, "/images/logo-email.png", width: 200, height: 52, altText: "Client Name");

            return builder.ToString();
        }

        /// <inheritdoc />
        public string GenerateVerificationEmailContentFor(Uri baseUrl, JobAlertSubscription subscription)
        {
            variationContextAccessor.VariationContext = new VariationContext(subscription.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            string emailTemplate = this.settingsPage.Value<IHtmlEncodedString>("verificationEmail", subscription.Culture, fallback: Fallback.ToLanguage)?.ToString() ?? string.Empty;

            return GenerateVerificationEmailContentFor(subscription, emailTemplate, this.GetVerificationLinkFor(baseUrl, subscription));
        }

        public string GenerateVerificationEmailContentFor(JobAlertSubscription subscription, string emailTemplate, string verificationLink)
        {
            if (subscription == null)
            {
                return "Could not generate a subscription email as the subscription data is empty.";
            }

            // Fresh builder per call — same reason as in GenerateAlertEmailContentFor above.
            var builder = serviceProvider.GetRequiredService<IEmailBuilder>();

            if (string.IsNullOrWhiteSpace(emailTemplate))
            {
                emailTemplate = GetFallbackVerificationTemplate();
            }

            emailTemplate = emailTemplate.Replace(PlaceholderConfirmLink, verificationLink);

            builder.AddText(emailTemplate, false);

            return builder.ToString();
        }

        private static string BuildJobAlertsList(IJobAlert alert, string? referrerQueryString)
        {
            var sb = new StringBuilder();

            sb.AppendLine("<ul>");

            foreach (var job in alert.Jobs)
            {
                sb.AppendFormat("<li><a href=\"{0}{1}\" target=\"_blank\" rel=\"noopener\">{2}</a> - {3}</li>\n", job.Url, referrerQueryString, job.Title, job.Location);
            }

            sb.AppendLine("</ul>");

            return sb.ToString();
        }

        /// <inheritdoc />
        public string GetAlertEmailSubjectLineFor(IJobAlert alert)
        {
            variationContextAccessor.VariationContext = new VariationContext(alert.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            string subject = this.settingsPage.Value<string>("jobAlertSubject", alert.Culture, fallback: Fallback.ToLanguage) ?? "Your new job alerts";

            if (string.IsNullOrEmpty(subject))
            {
                subject = "Your new job alerts";
            }

            return subject;
        }

        /// <inheritdoc />
        public string GetVerificationSubjectLine(string culture)
        {
            variationContextAccessor.VariationContext = new VariationContext(culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            string subject = this.settingsPage.Value<string>("verificationEmailSubject", culture, fallback: Fallback.ToLanguage) ?? "Please confirm your job alert subscription";

            if (string.IsNullOrEmpty(subject))
            {
                subject = "Please confirm your job alert subscription";
            }

            return subject;
        }

        /// <inheritdoc />
        public MailAddress GetFromEmail()
        {
            using (var scope = scopeProvider.CreateScope())
            {
                variationContextAccessor.VariationContext = new VariationContext(languageRepository.GetDefaultIsoCode()); // use default culture
            }

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            if (fromEmailAddress == null)
            {
                if (this.settingsPage == null)
                {
                    throw new ArgumentNullException("Job Alerts: Fatal error: the job alert settings page was null", nameof(this.settingsPage));
                }

                string defaultFromEmail = $"no-reply@{MailConfig.DefaultDomain}";

                string from = this.settingsPage.Value<string>("jobAlertFromEmail") ?? defaultFromEmail;
                string displayName = this.settingsPage.Value<string>("jobAlertFromName") ?? "Job Alerts";

                if (string.IsNullOrEmpty(from))
                {
                    from = defaultFromEmail;
                }

                if (string.IsNullOrEmpty(displayName))
                {
                    displayName = this.siteService?.GetSiteSettings()?.SiteName ?? "Job Alerts";
                }

                fromEmailAddress = new MailAddress(from, displayName);
            }

            return fromEmailAddress;
        }

        /// <inheritdoc />
        public string GetUnsubscribeUrlFor(Uri baseUrl, IJobAlert alert)
        {
            variationContextAccessor.VariationContext = new VariationContext(alert.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            var unsubscribePage = this.jobBoardSiteService.GetJobAlertUnsubscribePage() ?? throw new InvalidOperationException("Job Alerts: No unsubscribe page has been created therefore we cannot proceed with job alerts.");

            string url = GetUrlFor(baseUrl, unsubscribePage, alert.Culture);

            return CreateUnsubscribeUrlForAlert(url, alert);
        }

        public string GetVerificationUrlFor(Uri baseUrl, JobAlertSubscription subscription)
        {
            variationContextAccessor.VariationContext = new VariationContext(subscription.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            var verificationPage = this.jobBoardSiteService.GetJobAlertSubscribePage() ?? throw new InvalidOperationException("Job Alerts: No subscribe page has been created therefore we cannot proceed with verification of email.");

            string url = GetUrlFor(baseUrl, verificationPage, subscription.Culture);

            return CreateVerificationUrlForSubscription(url, subscription);
        }

        public string GetResubscribeUrlFor(Uri baseUrl, IJobAlert alert)
        {
            variationContextAccessor.VariationContext = new VariationContext(alert.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            var subscribePage = this.jobBoardSiteService.GetJobAlertSubscribePage() ?? throw new InvalidOperationException("Job Alerts: No unsubscribe page has been created therefore we cannot proceed with job alerts.");

            string url = GetUrlFor(baseUrl, subscribePage, alert.Culture);

            return CreateResubscribeUrlForAlert(url, alert);
        }

        /// <summary>
        /// Generates the unsubscribe a href link for a given alert
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="alert">The alert</param>
        /// <returns>An HTML a href link to a URL that when clicked will unsubscribe the subscription</returns>
        private string GetUnsubscribeLinkFor(Uri baseUrl, IJobAlert alert)
        {
            variationContextAccessor.VariationContext = new VariationContext(alert.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            var url = this.GetUnsubscribeUrlFor(baseUrl, alert);

            string linkName = this.settingsPage.Value<string>("jobAlertUnsubscribeText", alert.Culture, fallback: Fallback.ToLanguage) ?? string.Empty;

            if (string.IsNullOrEmpty(linkName))
            {
                linkName = this.jobBoardSiteService.GetJobAlertUnsubscribePage()?.Name ?? string.Empty;
            }

            return GenerateLinkHrefFor(url, linkName);
        }

        /// <summary>
        /// Generates the verification / confirmation href link for a given subscription
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="subscription">The subscription</param>
        /// <returns>An HTML a href link to a URL that when clicked will confirm the subscription</returns>
        /// <remarks>This is the link a new subscription clicks to confirm their email</remarks>
        private string GetVerificationLinkFor(Uri baseUrl, JobAlertSubscription subscription)
        {
            variationContextAccessor.VariationContext = new VariationContext(subscription.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            var url = this.GetVerificationUrlFor(baseUrl, subscription);

            string linkName = this.settingsPage.Value<string>("confirmLinkText", subscription.Culture, fallback: Fallback.ToLanguage) ?? string.Empty;

            if (string.IsNullOrEmpty(linkName))
            {
                linkName = this.jobBoardSiteService.GetJobAlertSubscribePage()?.Name ?? string.Empty;
            }

            return GenerateLinkHrefFor(url, linkName);
        }

        private string GetResubscribeLinkFor(Uri baseUrl, IJobAlert alert)
        {
            variationContextAccessor.VariationContext = new VariationContext(alert.Culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            var url = this.GetResubscribeUrlFor(baseUrl, alert);

            string linkName = this.settingsPage.Value<string>("jobAlertResubscribeText", alert.Culture, fallback: Fallback.ToLanguage) ?? string.Empty;

            if (string.IsNullOrEmpty(linkName))
            {
                linkName = this.jobBoardSiteService.GetJobAlertSubscribePage()?.Name ?? string.Empty;
            }

            return GenerateLinkHrefFor(url, linkName);
        }

        /// <inheritdoc />
        public string GetSignUpSuccessMessage(string culture)
        {
            variationContextAccessor.VariationContext = new VariationContext(culture);

            using var _ = umbracoContextFactory.EnsureUmbracoContext();

            return this.settingsPage.Value<IHtmlEncodedString>("signUpSuccess", culture, fallback: Fallback.ToLanguage)?.ToString() ?? "Success";
        }

        /// <inheritdoc />
        public static string CreateUnsubscribeUrlForAlert(string baseUrl, IJobAlert alert)
        {
            return string.Format("{0}?id={1}&email={2}", baseUrl, Uri.EscapeDataString(alert.SubscriptionId.ToString()), Uri.EscapeDataString(alert.EmailTo));
        }

        /// <inheritdoc />
        public static string CreateResubscribeUrlForAlert(string baseUrl, IJobAlert alert)
        {
            return string.Format("{0}?id={1}&email={2}&resubscribe=true", baseUrl, Uri.EscapeDataString(alert.SubscriptionId.ToString()), Uri.EscapeDataString(alert.EmailTo));
        }

        /// <inheritdoc />
        public static string CreateVerificationUrlForSubscription(string baseUrl, JobAlertSubscription subscription)
        {
            return string.Format("{0}?id={1}&email={2}", baseUrl, Uri.EscapeDataString(subscription.Id.ToString()), Uri.EscapeDataString(subscription.Email));
        }

        /// <inheritdoc />
        public static string GenerateLinkHrefFor(string url, string linkName)
        {
            return string.Format("<a href=\"{0}\" target=\"_blank\" rel=\"noopener\">{1}</a>", url, linkName);
        }

        /// <summary>
        /// Gets a simple fallback job alert email template in case the original can't be fetched and also used in testing
        /// </summary>
        public static string GetFallbackAlertTemplate()
        {
            return string.Format("<p>You have received {0} new job alerts</p>{1}</p><hr><p>You can {2}</p>", PlaceholderNumJobs, PlaceholderJobsList, PlaceholderUnsubscribeLink);
        }

        /// <summary>
        /// Gets a simple fallback verification email template in case the original can't be fetched and also used in testing
        /// </summary>
        public static string GetFallbackVerificationTemplate()
        {
            return string.Format("<p>Please can you confirm your job alerts subscription by clicking the link below</p><p>{0}</p>", PlaceholderConfirmLink);
        }

        private static string GetUrlFor(Uri baseUrl, PublishedContentWrapped content, string? culture)
        {
            string url;

            if (content.HasUrlFor(culture))
            {
                url = content.Url(culture: culture);
            }
            else
            {
                url = content.Url(culture: content.Cultures.FirstOrDefault().Key);
            }

            return baseUrl.Combine(url);
        }

        /// <summary>
        /// Checks if a job alert is nearing its expiration date.
        /// </summary>
        /// <param name="jobAlert">The job alert</param>
        /// <param name="expiryMonths">The number of months it can be since it's creation date</param>
        /// <param name="expiryDays">The number of days before we look back</param>
        /// <returns>True if nearing expiration; otherwise false</returns>
        public static bool IsNearingExpirationDate(IJobAlert jobAlert, int expiryMonths, int expiryDays)
        {
            DateTime expiryDate = jobAlert.CreateDate.AddMonths(expiryMonths);

            // Compute the time span until expiry.
            TimeSpan timeUntilExpiry = expiryDate - DateTime.Now;

            // Check if the expiry date is within one week (and not in the past).
            bool isExpiringSoon = timeUntilExpiry.TotalDays <= expiryDays && timeUntilExpiry.TotalDays >= 0;

            return isExpiringSoon;
        }
    }
}
