using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Language;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Ph.JobsBoard.Language
{
    /// <summary>
    /// Service for "detecting" a user's origin based on country and language. It is normally called from JS via the origin.js script.
    /// </summary>
    /// <remarks>
    /// See origin.js and the /Nav/LocationAlert.js and also check whether 'Featured:OriginDetection' is 'true' in appSettings.json 
    /// </remarks>
    public sealed class OriginDetectionService : IOriginDetectionService
    {
        private readonly ILocalizationService localizationService;
        private readonly ILanguageService languageService;
        private readonly ICachedJobService cachedJobService;

        public OriginDetectionService(ILanguageService languageService, ILocalizationService localizationService, ICachedJobService cachedJobService)
        {
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.languageService = languageService ?? throw new ArgumentNullException(nameof(languageService));
            this.cachedJobService = cachedJobService ?? throw new ArgumentNullException(nameof(cachedJobService));
        }

        /// <summary>
        /// Tries to suggest the same page on a different language site to the user based on their country code and language codes.
        /// </summary>
        /// <param name="currentPage">The current page being viewed</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="countryCode">The detected two letter language code eg. GB or US</param>
        /// <param name="siteCodes">The potential site culture codes for this country code</param>
        /// <param name="languageCodes">The browser language codes for the user </param>
        /// <param name="jobId">For job pages, this is the job ID</param>
        /// <returns>Information on a site that best fits the user data</returns>
        public async Task<LangData> GetSuggestedSite(IPublishedContent currentPage, HttpRequest request, string countryCode, string[]? siteCodes = null, string[]? languageCodes = null, string? jobId = null, CancellationToken cancellationToken = default)
        {
            var culture = GetSiteCode(siteCodes, languageCodes);

            CultureUrl? found = null;

            if (culture != null)
            {
                // If it's a job ID we need to retrieve the cached job page so it gets the correct URL
                if (currentPage is JobDetail jobPage && !string.IsNullOrEmpty(jobId))
                {
                    var job = await cachedJobService.GetJobById(jobPage, jobId, request, culture, cancellationToken: cancellationToken);

                    if (job != null)
                    {
                        currentPage = job;
                    }
                }

                found = languageService.GetLanguageFor(currentPage, culture, request, includeQueryString: false);
            }

            if (found == null)
            {
                if (languageCodes != null && languageCodes.Length != 0)
                {
                    foreach (var langCode in languageCodes)
                    {
                        found = languageService.GetLanguageFor(currentPage, langCode, request, includeQueryString: false);

                        if (found != null)
                        {
                            break;
                        }
                    }
                }
                else
                {
                    if (siteCodes != null)
                    {
                        found = languageService.GetLanguageFor(currentPage, siteCodes[0], request, includeQueryString: false);
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            var dict = localizationService.GetDictionaryItemByKey("Switch");
            var buttonText = dict?.Translations.FirstOrDefault(x => x.LanguageIsoCode != null && x.LanguageIsoCode.InvariantEquals(found?.Culture))?.Value ?? "Switch";

            dict = localizationService.GetDictionaryItemByKey("Switch To Site");
            var messageText = dict?.Translations.FirstOrDefault(x => x.LanguageIsoCode != null && x.LanguageIsoCode.InvariantEquals(found?.Culture))?.Value ?? "Switch to {{site}} instead?";

            return new LangData()
            {
                CountryCode = countryCode,
                CultureUrl = found ?? new CultureUrl(),
                ButtonText = buttonText,
                MessageText = messageText.Replace("{{site}}", "<strong>" + found?.DisplayName + "</strong>")
            };

        }

        /// <summary>
        /// When there is more than one potential site code we use the language code to select the best option
        /// </summary>
        /// <param name="siteCodes">The list of sitecodes</param>
        /// <param name="languageCodes">The list of language codes</param>
        /// <returns>The best match</returns>
        private static string? GetSiteCode(string[]? siteCodes = null, string[]? languageCodes = null)
        {
            if (siteCodes != null && siteCodes.Length != 0)
            {
                // If there's only one option, it's gotta be that!

                if (siteCodes.Length == 1)
                {
                    return siteCodes[0] ?? "";
                }

                if (languageCodes != null)
                {
                    // Check for exact match

                    foreach (var lang in languageCodes)
                    {
                        foreach (var siteCode in siteCodes)
                        {
                            if (siteCode.InvariantEquals(lang))
                            {
                                return siteCode;
                            }
                        }
                    }

                    // Check if site culture contains language code

                    foreach (var lang in languageCodes)
                    {
                        foreach (var siteCode in siteCodes)
                        {
                            if (siteCode.InvariantContains(lang))
                            {
                                return siteCode;
                            }
                        }
                    }

                    // Check if site culture contains the first two characters of language code

                    foreach (var lang in languageCodes)
                    {
                        foreach (var siteCode in siteCodes)
                        {
                            if (siteCode.InvariantContains(lang[..2]))
                            {
                                return siteCode;
                            }
                        }
                    }
                }

                return siteCodes[0];
            }

            return null;
        }
    }

}
