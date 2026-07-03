namespace Ph.Ats.WorkdayDirect.Soap
{
    /// <summary>
    /// Service for loading XML templates used to generate SOAP requests
    /// </summary>
    public interface IXmlTemplateLoader
    {
        /// <summary>
        /// Attempts to load the XML template from a given location
        /// </summary>
        /// <param name="folderName">The folder containing the templates</param>
        /// <param name="templateName">The file name of the template</param>
        /// <param name="ct">An optional cancellation token</param>
        /// <returns>A string containg the XML template</returns>
        Task<string> LoadXmlTemplateAsync(string folderName, string templateName, CancellationToken ct = default);
    }
}