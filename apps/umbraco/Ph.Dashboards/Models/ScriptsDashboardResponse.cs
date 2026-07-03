namespace Ph.Dashboards.Models
{
    /// <summary>
    /// Response model for the Embedded Scripts dashboard
    /// </summary>
    public sealed class ScriptsDashboardResponse
    {
        public ScriptsDashboardResponse()
        {
            this.Pages = [];
            this.Classifications = [];
        }

        /// <summary>
        /// All pages that have embedded scripts, including Site Settings
        /// </summary>
        public List<PageScripts> Pages { get; set; }

        /// <summary>
        /// Every cookie classification configured in the back-office, so the dashboard can
        /// render a chip for each even when no script is currently using it.
        /// </summary>
        public List<ClassificationInfo> Classifications { get; set; }
    }

    public sealed class ClassificationInfo
    {
        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }
}
