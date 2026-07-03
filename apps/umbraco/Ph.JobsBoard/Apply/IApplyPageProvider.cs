using Ph.BasePackage.Configuration;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Resolves the Umbraco application page for an application form provider.
    /// </summary>
    /// <summary>
    /// Defines the contract for a provider that retrieves application page information.
    /// This interface is used to abstract the retrieval of specific application page details,
    /// allowing for different implementations based on content type or culture.
    /// </summary>
    public interface IApplyPageProvider
    {
        /// <summary>
        /// Gets the specific form provider associated with this application page provider.
        /// This allows for different form handling mechanisms to be plugged in.
        /// </summary>
        ApplicationFormProvider Provider { get; }

        /// <summary>
        /// Gets the content type alias that this provider is responsible for.
        /// This is crucial for identifying the correct Umbraco document type.
        /// </summary>
        string ContentTypeAlias { get; }

        /// <summary>
        /// Retrieves the application page content for a given culture.
        /// </summary>
        /// <param name="culture">The culture code (e.g., "en-US", "fr-FR") for which to retrieve the page.</param>
        /// <returns>An instance of <see cref="ApplicationPageBase"/> representing the apply page for the specified culture, or <c>null</c> if not found.</returns>
        ApplicationPageBase? GetApplyPage(string culture);
    }
}
