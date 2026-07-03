using Ph.BasePackage.Configuration;

namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Represents a request for generic application form content.
    /// </summary>
    public sealed record ApplicationFormContentRequest
    {
        public ApplicationFormProvider Provider { get; init; }

        public string? LanguageCode { get; init; }
    }

    /// <summary>
    /// Represents provider-agnostic application form content sourced from Umbraco.
    /// </summary>
    public sealed record ApplicationFormContentDto
    {
        public string? Source { get; init; }

        public bool DynamicSourceEnabled { get; init; }

        public ApplicationSuccessPageDto? SuccessPageContent { get; init; }

        public string? IntroHeading { get; init; }

        public string? IntroContentHtml { get; init; }

        public string? JobNotFoundHeading { get; init; }

        public string? JobNotFoundMessageHtml { get; init; }

        public string? CrmConsentMessageHtml { get; init; }

        public string? DataProtectionConsentLabel { get; init; }

        public string? AlreadyAppliedAlert { get; init; }

        public string? AlreadyAppliedCopyHtml { get; init; }

        public IReadOnlyDictionary<string, ApplicationSectionContentDto> Sections { get; init; } =
            new Dictionary<string, ApplicationSectionContentDto>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Represents the content metadata for the application completed page used after a successful submission.
    /// </summary>
    public sealed record ApplicationSuccessPageDto
    {
        public Guid Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string ContentType { get; init; } = string.Empty;

        public DateTime CreateDate { get; init; }

        public DateTime UpdateDate { get; init; }

        public ApplicationSuccessPageRouteDto? Route { get; init; }

        public IReadOnlyDictionary<string, ApplicationSuccessPageCultureDto>? Cultures { get; init; }
    }

    /// <summary>
    /// Represents route information for the application completed page.
    /// </summary>
    public sealed record ApplicationSuccessPageRouteDto
    {
        public string Path { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents culture-specific route information for the application completed page.
    /// </summary>
    public sealed record ApplicationSuccessPageCultureDto
    {
        public string Path { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents generic content metadata for a rendered form section.
    /// </summary>
    /// <summary>
    /// Represents the data transfer object for an application form section's content.
    /// This record encapsulates the localized and configurable aspects of a section within an application form.
    /// </summary>
    public sealed record ApplicationSectionContentDto
    {
        /// <summary>
        /// Gets or initializes the heading text for the application form section.
        /// </summary>
        public string? Heading { get; init; }

        /// <summary>
        /// Gets or initializes the description content for the application form section, formatted as HTML.
        /// This allows for rich text formatting to provide more detailed information or instructions to the user.
        /// </summary>
        public string? DescriptionHtml { get; init; }

        /// <summary>
        /// Gets or initializes a boolean value indicating whether the application form section is currently enabled.
        /// If true, the section is visible and interactive; if false, it may be hidden or disabled.
        /// </summary>
        public bool? Enabled { get; init; }
    }
}
