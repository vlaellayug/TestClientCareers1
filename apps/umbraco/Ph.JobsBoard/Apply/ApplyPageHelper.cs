using System.Diagnostics.CodeAnalysis;
using Ph.BasePackage.Configuration;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Helper class for application form pages, providing methods to retrieve aliases and script filenames based on the application form provider.
    /// </summary>
    public static class ApplyPageHelper
    {
        public const string WorkdayApplyAlias = "workdayApplicationPage";
        public const string GreenhouseApplyAlias = "greenhouseApplicationPage";
        public const string SuccessFactorsApplyAlias = "successFactorsApplicationPage";
        public const string AshbyApplyAlias = "ashbyApplicationPage";
        public const string IcimsApplyAlias = "icimsApplicationPage";
        public const string MockApplyAlias = "mockApplicationPage";

        /// <summary>
        /// Tries to get the alias for the application page based on the specified form provider.
        /// </summary>
        /// <param name="formProvider">The configured form provider</param>
        /// <param name="alias">The alias, when the method returns true, otherwise an empty string</param>
        /// <returns>True if the page alias is found, otherwise false</returns>
        public static bool TryGetApplyPageAlias(ApplicationFormProvider formProvider, [NotNullWhen(returnValue: true)] out string alias)
        {
            alias = string.Empty;

            switch (formProvider)
            {
                case ApplicationFormProvider.None:
                    return false;

                case ApplicationFormProvider.Workday:
                    alias = WorkdayApplyAlias;
                    return true;

                case ApplicationFormProvider.Greenhouse:
                    alias = GreenhouseApplyAlias;
                    return true;

                case ApplicationFormProvider.SuccessFactors:
                    alias = SuccessFactorsApplyAlias;
                    return true;

                case ApplicationFormProvider.Ashby:
                    alias = AshbyApplyAlias;
                    return true;

                case ApplicationFormProvider.Icims:
                    alias = IcimsApplyAlias;
                    return true;

                case ApplicationFormProvider.FakeAts:
                    alias = MockApplyAlias;
                    return true;
            }

            return false;
        }
    }
}
