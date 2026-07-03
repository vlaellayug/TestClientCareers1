namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// The applicant source matching mode
    /// </summary>
    public enum MatchingMode
    {
        /// <summary>
        /// No sources are used, all sources are ignored.
        /// </summary>
        None,

        /// <summary>
        /// Fetches all sources from Workday and attempts to match the incoming source against them or it's alias.
        /// </summary>
        Auto,

        /// <summary>
        /// Only allows sources that are explicitly present in the sources list (or aliases thereof).
        /// </summary>
        Include,

        /// <summary>
        /// Allows any source EXCEPT for those in the sources list (or aliases thereof)
        /// </summary>
        Exclude
    }
}
