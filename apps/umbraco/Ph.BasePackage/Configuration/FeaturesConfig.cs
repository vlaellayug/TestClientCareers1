namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Gets the feature flag configuration
    /// </summary>
    /// <remarks>
    /// These should be overriden in appSettings.json if you need to change them globally
    /// </remarks>
    public sealed class FeaturesConfig
    {
        public const string ConfigSectionName = "Features";

        /// <summary>
        /// Whether to enable job alerts or not
        /// </summary>
        public bool JobAlerts { get; set; }

        /// <summary>
        /// Whether to enable the data layer script
        /// </summary>
        public bool DataLayer { get; set; }

        /// <summary>
        /// Whether to enable the search autocomplete
        /// </summary>
        public bool SearchAutoComplete { get; set; }

        /// <summary>
        /// Whether to enable the jobs grader in back-office
        /// </summary>
        public bool JobGrader { get; set; } = true;

        /// <summary>
        /// Whether to enable the Content Grader and related content app
        /// </summary>
        public bool ContentGrader { get; set; } = true;

        /// <summary>
        /// Whether to enable the origin detection (for location detection)
        /// </summary>
        public bool OriginDetection { get; set; }

        /// <summary>
        /// Whether the media classifier is enabled
        /// </summary>
        public bool MediaClassifier { get; set; } = true;

        /// <summary>
        /// Whether the media translator is enabled (that translates media alt text to different languages)
        /// </summary>
        public bool MediaTranslator { get; set; } = true;

        /// <summary>
        /// Whether to enable Open AI related features
        /// </summary>
        public OpenAIFeatures OpenAI { get; set; } = new OpenAIFeatures();

        /// <summary>
        /// Whether the recognitions is enabled
        /// </summary>
        public bool Recognitions { get; set; }

        /// <summary>
        /// Gets whether application forms are enabled. See <see cref="ApplicationFormProvider"/> for which provider is used.
        /// </summary>
        public bool ApplicationForms { get; set; }

        /// <summary>
        /// When application forms are enabled via <see cref="ApplicationForms"/>, this specifies which provider is used to handle job applications.
        /// </summary>
        public ApplicationFormProvider ApplicationFormProvider { get; set; } = ApplicationFormProvider.None;

        /// <summary>
        /// Gets whether application forms are fully enabled (ie. the feature flag is on and a provider is selected). This is the main flag to check in code when determining whether to run application form related logic or not.
        /// </summary>
        public bool ApplicationsFormsEnabled => ApplicationForms && ApplicationFormProvider != ApplicationFormProvider.None;

        /// <summary>
        /// Gets whether the CV parsing function is enabled. Requires <see cref="ApplicationForms"/> to be enabled"/>
        /// </summary>
        public bool CvParsing { get; set; }

        /// <summary>
        /// Gets whether we integrate with the CRM system (eg. Gem) to create candidates durig the application process
        /// </summary>
        public bool CrmCandidateCreation { get; set; }

        /// <summary>
        /// Whether to enable the cookie video consent logic when displaying third party videos
        /// </summary>
        public bool CookieVideoConsent { get; set; }

        /// <summary>
        /// When enabled, overrides the default webhook domain using the Frontend.BaseUrl
        /// </summary>
        public bool WebhookOverride { get; set; }

        /// <summary>
        /// Whether the Alumni feature is enabled (parallel auth + storage pipeline for ex-employees).
        /// When disabled, the AlumniOAuthClientSeeder removes the seeded OpenIddict client so the
        /// password-grant surface cannot be reached.
        /// </summary>
        public bool Alumni { get; set; }
    }
}
