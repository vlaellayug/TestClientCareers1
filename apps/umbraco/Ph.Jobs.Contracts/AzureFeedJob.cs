namespace Ph.Jobs.Contracts
{
    /// <summary>
    /// Represents a job in the XML feed. Allows us to manipulate the reference.
    /// </summary>
    public sealed class AzureFeedJob : AzureJob
    {
        private string? originalReference;

        /// <summary>
        /// The original job reference
        /// </summary>
        public string OriginalReference { get => originalReference ?? this.Reference; set => originalReference = value; }

        /// <summary>
        /// Captures the canonical (untranslated) <see cref="AzureJobResult.WorkPattern"/> as it
        /// arrived from Azure Search. Set by the feed pipeline before <see cref="IJobResultLocalizer"/>
        /// substitutes the translated display value, so feed projections that map to fixed ATS
        /// vocabularies (Indeed remote type, LinkedIn workplace type) still see the English value.
        /// </summary>
        public string? CanonicalWorkPattern { get; set; }

        /// <summary>
        /// Captures the canonical (untranslated) <see cref="AzureJobResult.ExperienceLevel"/> as it
        /// arrived from Azure Search. Set by the feed pipeline before <see cref="IJobResultLocalizer"/>
        /// substitutes the translated display value, so feed projections that map to fixed ATS
        /// vocabularies (LinkedIn experience level) still see the English value.
        /// </summary>
        public string? CanonicalExperienceLevel { get; set; }

        /// <summary>
        /// Captures the canonical (untranslated) <see cref="AzureJobResult.ContractType"/> for use
        /// by feed projections (e.g. LinkedIn job type) whose keyword mappings are English-only.
        /// </summary>
        public string? CanonicalContractType { get; set; }

        /// <summary>
        /// Captures the canonical (untranslated) <see cref="AzureJobResult.EmploymentType"/> for use
        /// by feed projections (e.g. LinkedIn job type) whose keyword mappings are English-only.
        /// </summary>
        public string? CanonicalEmploymentType { get; set; }

        /// <summary>
        /// Gets the Indeed remote type value, derived from the canonical (English) <see cref="AzureJobResult.WorkPattern"/>
        /// so the feed value remains a fixed Indeed-vocabulary string regardless of the requested culture.
        /// </summary>
        /// <remarks>
        /// We first check the canonical work pattern and then if that is empty we look at the <see cref="AzureJobResult.Remote"/> flag.
        /// </remarks>
        public string IndeedRemoteType
        {
            get
            {
                var canonical = this.CanonicalWorkPattern ?? this.WorkPattern;

                if (!string.IsNullOrEmpty(canonical))
                {
                    if (canonical.Contains("hybrid", StringComparison.OrdinalIgnoreCase))
                    {
                        return "Hybrid remote";
                    }
                    else if (canonical.Contains("remote", StringComparison.OrdinalIgnoreCase))
                    {
                        return "Fully remote";
                    }

                    return string.Empty;
                }
                else if (this.Remote)
                {
                    return "Fully remote";
                }

                return string.Empty;
            }
        }
    }
}
