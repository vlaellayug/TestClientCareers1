namespace Ph.Ats.WorkdayDirect.Config
{
    public sealed class WorkdayApply
    {
        /// <summary>
        /// Gets the initial recruiting stage for new applications.
        /// </summary>
        /// <remarks>
        /// This MUST match the name of a recruiting stage in Workday.
        /// </remarks>
        public string InitialRecruitingStage { get; set; } = "REVIEW";

        /// <summary>
        /// Gets the default language ability type used for applications.
        /// </summary>
        public string DefaultLanguageAbilityType { get; set; } = "Overall";

        /// <summary>
        /// Gets the label substring used to pre-select the phone type on the application form.
        /// </summary>
        /// <remarks>
        /// Phone type option ids are dynamic Workday reference ids, so the default is resolved by
        /// matching this substring against the option labels at form build time. When no option label
        /// matches, no default is applied and the candidate must choose. Set to empty to disable.
        /// </remarks>
        public string DefaultPhoneTypeLabel { get; set; } = "Mobile";

        /// <summary>
        /// Gets or sets a value indicating whether candidates can supply a preferred name in addition
        /// to their legal name.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Workday only accepts a Preferred Name when the "Collect Preferred Names"
        /// check box is enabled on Edit Tenant Setup - Recruiting in the target tenant; sending one while the
        /// tenant setting is off causes the whole application to be rejected. Keep this off until the tenant
        /// setting has been confirmed enabled and verified against the tenant. When off, the preferred-name
        /// fields are not shown on the form and Preferred_Name is never sent, regardless of any supplied value.
        /// </remarks>
        public bool CollectPreferredName { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether candidates can supply a street address (Address Line 1)
        /// in addition to the city, region, and postal code.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Address Line 1 is a globally scoped Workday address component, but the
        /// tenant may not accept it for every country (Workday validates address components per country and
        /// rejects the whole application if an invalid component is sent). Keep this off until it has been
        /// confirmed valid for the tenant's country set. When off, the address field is not shown on the form
        /// and Address_Line_1 is never sent, regardless of any supplied value.
        /// </remarks>
        public bool CollectStreetAddress { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether candidates can supply a Language Ability Type and
        /// Language Proficiency level for each language they add.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. The global Language_Ability_Type_ID and Language_Proficiency_ID reference
        /// lists include values outside the tenant's configured levels, which Workday rejects on Put_Candidate.
        /// Keep this off until the corresponding <c>WorkdayLookupFilters</c> allowlists (AllowedIds) for
        /// <c>Language_Ability_Type_ID</c> and <c>Language_Proficiency_ID</c> have been configured with the
        /// tenant's enabled values and verified. When off, the ability and proficiency fields are not shown on
        /// the form; the filtered default ability type is sent and no proficiency is sent, as before.
        /// </remarks>
        public bool CollectLanguageAbility { get; set; } = false;

        /// <summary>
        /// Gets or sets the configuration for mapping and filtering applicant sources.
        /// </summary>
        public WorkdaySourceMapping SourceMapping { get; set; } = new();
    }
}
