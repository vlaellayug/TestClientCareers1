using Microsoft.AspNetCore.Http;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.Import.Ats.Workday
{
    public class WorkdayApplicationUrlService : IApplicationUrlService
    {
        /// <summary>
        /// These cultures will need to be updated and checked depending on the languages available in Workday and
        /// the cultures added in Umbraco
        /// </summary>
        private static readonly Dictionary<string, string> UmbracoWorkdayCultureMap = new()
        {
            { "en", "en-US" },
            { "fr", "fr-FR" },
            { "fr-ca", "fr-CA" },
            { "it", "it-IT" },
            { "nl", "nl-NL" },
            { "ja", "ja-JP"},
            { "es", "es"},
            { "de", "de-DE"},
            { "ko", "ko-KR"},
            { "id", "id-ID" },
            { "tr", "tr-TR"},
            { "zh-Hans", "zh-CN"},
            { "zh-Hant", "zh-TW"},
            { "pt-BR", "pt-BR"},
            { "pt", "pt-BR"},
            { "th", "th-TH"},
            { "hu", "hu-HU"},
            { "pl", "pl-PL"},
            { "zh", "zh-CN"},
        };

        public string? GetApplicationUrl(AzureJob job, string? culture, IQueryCollection? querystring = null)
        {
            if (!string.IsNullOrEmpty(job.ApplicationUrl) && !string.IsNullOrEmpty(culture) && Uri.TryCreate(job.ApplicationUrl, UriKind.Absolute, out var applyUrl))
            {
                string? workdayCulture;

                if (UmbracoWorkdayCultureMap.TryGetValue(culture, out var mappedCulture))
                {
                    workdayCulture = mappedCulture;
                }
                else
                {
                    workdayCulture = culture;
                }

                return applyUrl.GetLeftPart(UriPartial.Authority) + '/' + workdayCulture + applyUrl.LocalPath;
            }

            return job.ApplicationUrl;
        }
    }
}
