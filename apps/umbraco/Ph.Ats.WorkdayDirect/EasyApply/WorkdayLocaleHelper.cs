namespace Ph.Ats.WorkdayDirect.EasyApply
{
    /// <summary>
    /// Normalizes optional language codes for the Workday generic application flow.
    /// </summary>
    internal static class WorkdayLocaleHelper
    {
        /// <summary>
        /// Returns the supplied language code or <see langword="null"/> when no explicit locale was requested.
        /// </summary>
        public static string? ResolveLocale(string? languageCode)
        {
            return string.IsNullOrWhiteSpace(languageCode) ? null : languageCode;
        }
    }
}
