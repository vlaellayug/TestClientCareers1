using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Reads the existing apply pages from Umbraco and maps them into a generic application content model.
    /// </summary>
    public sealed class UmbracoApplicationFormContentProvider : IApplicationFormContentProvider
    {
        private readonly IJobBoardSiteService siteService;
        private readonly IVariationContextAccessor variationContextAccessor;
        private readonly ILocalizationService localizationService;
        private readonly IMemoryCache memoryCache;
        private readonly ILogger<UmbracoApplicationFormContentProvider> logger;

        public UmbracoApplicationFormContentProvider(IJobBoardSiteService siteService, IVariationContextAccessor variationContextAccessor, ILocalizationService localizationService, IMemoryCache memoryCache, ILogger<UmbracoApplicationFormContentProvider> logger)
        {
            this.siteService = siteService;
            this.variationContextAccessor = variationContextAccessor;
            this.localizationService = localizationService;
            this.memoryCache = memoryCache;
            this.logger = logger;
        }

        /// <inheritdoc />
        public Task<ApplicationFormContentDto> GetContentAsync(ApplicationFormContentRequest request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var languageCode = SetVariationContext(request.LanguageCode);
            var cacheKey = $"easy-apply-content:{request.Provider}:{languageCode}";

            var content = memoryCache.GetOrCreate(cacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);

                return request.Provider switch
                {
                    ApplicationFormProvider.Workday => MapWorkday(siteService.GetApplicationPage<WorkdayApplicationPage>()),
                    ApplicationFormProvider.Greenhouse => MapGreenhouse(siteService.GetApplicationPage<GreenhouseApplicationPage>()),
                    ApplicationFormProvider.SuccessFactors => MapSuccessFactors(siteService.GetApplicationPage<SuccessFactorsApplicationPage>()),
                    ApplicationFormProvider.Ashby => MapAshby(siteService.GetApplicationPage<AshbyApplicationPage>()),
                    ApplicationFormProvider.Icims => MapIcims(siteService.GetApplicationPage<IcimsApplicationPage>()),
                    ApplicationFormProvider.FakeAts => MapMock(siteService.GetApplicationPage<MockApplicationPage>()),
                    _ => new ApplicationFormContentDto()
                };
            }) ?? new ApplicationFormContentDto();

            return Task.FromResult(content);
        }

        /// <summary>
        /// Maps the Workday-specific application page content to a standardized application form DTO.
        /// </summary>
        /// <param name="page">The Umbraco content page containing Workday application settings.</param>
        /// <returns>A <see cref="ApplicationFormContentDto"/> containing the mapped content, or a default instance if the page is null.</returns>
        private ApplicationFormContentDto MapWorkday(WorkdayApplicationPage? page)
        {
            if (page is null)
            {
                // Log the absence of the page to assist in debugging content configuration issues in Umbraco.
                // Returning a default DTO prevents null reference exceptions in the calling service.
                logger.LogWarning("No Workday application page was found in Umbraco. Generic application content will use provider defaults.");
                return new ApplicationFormContentDto();
            }

            var baseContent = MapBase(page);

            // Use the 'with' expression to create a copy of the base content while injecting 
            // Workday-specific UI properties and specialized form sections.
            return baseContent with
            {
                Sections = MergeSections(
                    baseContent.Sections,
                    new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                    {
                        // Map specific Workday sections. Case-insensitive comparison is used in the dictionary 
                        // to ensure reliable section retrieval by key during rendering.
                        ["languageSkills"] = CreateSection(page.LanguagesHeading, page.LanguagesCopy, page.ShowLanguages),
                        ["skills"] = CreateSection(page.SkillsHeading, page.SkillsCopy, page.ShowSkill),
                        ["voluntaryDisclosures"] = CreateSection(page.VoluntaryDisclosuresHeading, page.VoluntaryDisclosuresCopy, true)
                    })
            };
        }

        private ApplicationFormContentDto MapGreenhouse(GreenhouseApplicationPage? page)
        {
            if (page is null)
            {
                logger.LogWarning("No Greenhouse application page was found in Umbraco. Generic application content will use provider defaults.");
                return new ApplicationFormContentDto();
            }

            return MapBase(page) with
            {
                Source = page.Source,
                DynamicSourceEnabled = page.DynamicSource
            };
        }

        private ApplicationFormContentDto MapSuccessFactors(SuccessFactorsApplicationPage? page)
        {
            if (page is null)
            {
                logger.LogWarning("No SuccessFactors application page was found in Umbraco. Generic application content will use provider defaults.");
                return new ApplicationFormContentDto();
            }

            var baseContent = MapBase(page);

            // Layer the SuccessFactors-specific jobApplicationDetails section content
            // (heading + copy) on top of the shared base sections. The form builder picks
            // it up via content.Sections["jobApplicationDetails"].
            return baseContent with
            {
                Sections = MergeSections(
                    baseContent.Sections,
                    new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["jobApplicationDetails"] = CreateSection(page.JobApplicationDetailsHeading, page.JobApplicationDetailsCopy)
                    })
            };
        }

        private ApplicationFormContentDto MapAshby(AshbyApplicationPage? page)
        {
            if (page is null)
            {
                logger.LogWarning("No Ashby application page was found in Umbraco. Generic application content will use provider defaults.");
                return new ApplicationFormContentDto();
            }

            return MapBase(page);
        }

        private ApplicationFormContentDto MapIcims(IcimsApplicationPage? page)
        {
            if (page is null)
            {
                logger.LogWarning("No iCIMS application page was found in Umbraco. Generic application content will use provider defaults.");
                return new ApplicationFormContentDto();
            }

            var baseContent = MapBase(page);

            // Layer iCIMS-specific conditional-section content (US visa, Brazil intern)
            // on top of the shared base sections. The form builder picks these up by
            // matching the Section ids declared in the EasyApply config's
            // ExtraFields.Sections[] entries.
            return baseContent with
            {
                Sections = MergeSections(
                    baseContent.Sections,
                    new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["usVisa"] = CreateSection(page.VisaHeading, page.VisaCopy),
                        ["brazilIntern"] = CreateSection(page.BrazilHeading, page.BrazilCopy)
                    })
            };
        }

        private ApplicationFormContentDto MapMock(MockApplicationPage? page)
        {
            if (page is null)
            {
                logger.LogWarning("No Mock application page was found in Umbraco. Generic application content will use provider defaults.");
                return new ApplicationFormContentDto();
            }

            return MapBase(page);
        }

        private ApplicationFormContentDto MapBase(ApplicationPageBase page)
        {
            var successPage = page.FirstChild<ApplicationCompletedPage>();

            if (successPage == null)
            {
                logger.LogWarning(
                    "Application page {PageName} ({PageKey}) does not have a published application completed child page. Success page content will be omitted.",
                    page.Name,
                    page.Key);
            }

            return new ApplicationFormContentDto
            {
                Source = page.Source,
                SuccessPageContent = successPage == null ? null : MapSuccessPage(successPage),
                IntroHeading = ToHtml(page.Heading),
                IntroContentHtml = page.BodyText?.Markup,
                JobNotFoundHeading = page.JobNotFoundHeading,
                JobNotFoundMessageHtml = ToHtml(page.JobNotFoundErrorMessage),
                CrmConsentMessageHtml = ToHtml(page.CrmConsentMessage),
                DataProtectionConsentLabel = page.DataProtectionConsentLabel,
                AlreadyAppliedAlert = page.AlreadyAppliedAlert,
                AlreadyAppliedCopyHtml = ToHtml(page.AlreadyAppliedCopy),
                Sections = CreateBaseSections(page)
            };
        }

        private static Dictionary<string, ApplicationSectionContentDto> CreateBaseSections(ApplicationPageBase page)
        {
            return new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["candidate"] = CreateSection(page.CandidateHeading, page.CandidateCopy),
                ["cv"] = CreateSection(page.CvHeading, page.CvCopy),
                ["screening"] = CreateSection(page.ScreeningHeading, page.ScreeningCopy),
                ["socialLinks"] = CreateSection(page.SocialLinksHeading, page.SocialLinksCopy, page.ShowSocialLinks),
                ["voluntaryDisclosures"] = CreateSection(page.VoluntaryDisclosuresHeading, page.VoluntaryDisclosuresCopy),
                ["dataProtection"] = CreateSection(page.DataProtectionHeading, page.DataProtectionCopy, page.ShowDataProtectionSection),
                ["educationExperience"] = CreateSection(page.EducationHeading, page.EducationCopy, page.ShowEducation),
                ["workExperience"] = CreateSection(page.EmploymentHeading, page.EmploymentCopy, page.ShowEmployment)
            };
        }

        private static ApplicationSuccessPageDto MapSuccessPage(ApplicationCompletedPage page)
        {
            Dictionary<string, ApplicationSuccessPageCultureDto>? cultures = null;

            if (page.ContentType.VariesByCulture() && page.Cultures.Count > 0)
            {
                cultures = page.Cultures
                    .ToDictionary(
                        x => x.Key,
                        x => new ApplicationSuccessPageCultureDto
                        {
                            Path = page.Url(x.Key)
                        },
                        StringComparer.OrdinalIgnoreCase);
            }

            return new ApplicationSuccessPageDto
            {
                Id = page.Key,
                Name = page.Name,
                ContentType = page.ContentType.Alias,
                CreateDate = page.CreateDate,
                UpdateDate = page.UpdateDate,
                Route = string.IsNullOrWhiteSpace(page.Url())
                    ? null
                    : new ApplicationSuccessPageRouteDto
                    {
                        Path = page.Url()
                    },
                Cultures = cultures
            };
        }

        private string SetVariationContext(string? languageCode)
        {
            var resolvedLanguage = string.IsNullOrWhiteSpace(languageCode)
                ? localizationService.GetDefaultLanguageIsoCode()
                : languageCode;

            variationContextAccessor.VariationContext = new VariationContext(resolvedLanguage);
            return resolvedLanguage;
        }

        private static ApplicationSectionContentDto CreateSection(string? heading, IHtmlEncodedString? descriptionHtml, bool? enabled = null)
        {
            return new ApplicationSectionContentDto
            {
                Heading = heading,
                DescriptionHtml = ToHtml(descriptionHtml),
                Enabled = enabled
            };
        }

        private static string? ToHtml(IHtmlEncodedString? value)
        {
            if (value is null)
            {
                return null;
            }

            var html = value.ToHtmlString();

            return string.IsNullOrWhiteSpace(html) ? null : html;
        }

        private static Dictionary<string, ApplicationSectionContentDto> MergeSections(IReadOnlyDictionary<string, ApplicationSectionContentDto> baseSections, IReadOnlyDictionary<string, ApplicationSectionContentDto> overrides)
        {
            var merged = new Dictionary<string, ApplicationSectionContentDto>(baseSections, StringComparer.OrdinalIgnoreCase);

            foreach (var entry in overrides)
            {
                merged[entry.Key] = entry.Value;
            }

            return merged;
        }
    }
}
