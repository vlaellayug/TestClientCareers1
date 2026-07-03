namespace Ph.Modules.ErrorHandling
{
    /// <summary>
    /// Represents error data
    /// </summary>
    public sealed class ErrorModel
    {
        public bool NotFound { get; set; } = false;

        public string Heading { get; set; } = string.Empty;

        public string PageTitle { get; set; } = string.Empty;

        public string SiteName { get; set; } = string.Empty;

        public string OrganisationName { get; set; } = string.Empty;

        public string ErrorUrl { get; set; } = string.Empty;
    }
}
