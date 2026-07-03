namespace Ph.Ats.Icims.Config
{
    /// <summary>
    /// Tenant configuration for the iCIMS Easy Apply integration. Bound from
    /// <c>PhCreative:Icims:EasyApply</c>. Owns the constants the application transaction
    /// needs (candidate folder, workflow status, source-tracking values) and the
    /// configurable extra-fields block.
    /// </summary>
    public sealed class IcimsEasyApplyConfig
    {
        /// <summary>
        /// Configuration section name (relative to <c>PhCreative:Icims</c>).
        /// </summary>
        public const string ConfigSectionName = "EasyApply";

        /// <summary>
        /// iCIMS folder id to place new candidates into. DiDi sandbox uses
        /// <c>D32007</c> (<c>Cand:Active</c>); the legacy <c>D32006</c> /
        /// <c>Cand:Unreviewed</c> is configured as inactive on this tenant.
        /// </summary>
        public string CandidateFolderId { get; set; } = "D32007";

        /// <summary>
        /// Display value of the candidate folder. Sent in the <c>folder.value</c>
        /// member of the <c>/people</c> payload for traceability.
        /// </summary>
        public string CandidateFolderValue { get; set; } = "Cand:Active";

        /// <summary>
        /// Status id used for the initial recruiting workflow entry. iCIMS list-node
        /// ids in this tenant follow the <c>C####</c> convention.
        /// </summary>
        public string WorkflowStatusId { get; set; } = "C2010";

        /// <summary>
        /// Static <c>sourcechannel</c> value attached to every workflow submission.
        /// </summary>
        public string SourceChannel { get; set; } = "Applied";

        /// <summary>
        /// Static <c>source</c> value attached to every workflow submission.
        /// </summary>
        public string Source { get; set; } = "DiDi Career Website";

        /// <summary>
        /// Static <c>sourcename</c> value attached to every workflow submission.
        /// </summary>
        public string SourceName { get; set; } = "DiDi Career Website";

        /// <summary>
        /// Maximum permitted CV/resume size in bytes. iCIMS caps the binary at 10 MB.
        /// </summary>
        public long ResumeMaxBytes { get; set; } = 10 * 1024 * 1024;

        /// <summary>
        /// Field map, picklists, conditional sections, and static data sources.
        /// </summary>
        public IcimsExtraFieldsConfig ExtraFields { get; set; } = new();
    }
}
