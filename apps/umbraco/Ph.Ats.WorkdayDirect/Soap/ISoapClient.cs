using Ph.Ats.WorkdayDirect.Soap.Models;

namespace Ph.Ats.WorkdayDirect.Soap
{
    /// <summary>
    /// Defines methods for interacting with SOAP-based services, including processing XML templates and making SOAP requests over HTTP.
    /// </summary>
    /// <remarks>This interface provides functionality for working with SOAP services, including processing
    /// XML templates with dynamic replacements and sending requests to SOAP endpoints. It supports asynchronous
    /// operations and allows customization of service endpoints, request templates, and cancellation tokens.</remarks>
    public interface ISoapClient
    {
        /// <summary>
        /// Used to replace placeholders in an XML template with the passed replacement values
        /// </summary>
        /// <param name="xml">The XML template content</param>
        /// <param name="replacements">A dictionary of replacements values that match on key and replace with value</param>
        /// <returns>The updated XML template</returns>
        string ProcessReplacementsInXmlTemplate(string xml, Dictionary<string, string>? replacements = null);

        /// <summary>
        /// Makes a SOAP request with a given service and XML template and serialises the response as an object
        /// </summary>
        /// <typeparam name="T">The type of expected object</typeparam>
        /// <param name="serviceType">The SOAP service to call</param>
        /// <param name="xmlTemplate">The XML template used for the request</param>
        /// <param name="replacements">Any parameters to pass as replacements in the XML template</param>
        /// <param name="languageCode">An optional language code to include in the request options for context-aware authentication and logging.</param>
        /// <param name="ct">An optional cancellation token</param>
        /// <returns>A SOAP response</returns>
        Task<SoapResponse<T>> MakeRequestAsync<T>(ServiceType serviceType, string xmlTemplate, Dictionary<string, string>? replacements = null, string? languageCode = null, CancellationToken ct = default) where T : class;

        /// <summary>
        /// Makes a SOAP request to a specified endpoint with a given XML template and serialises the response as an object
        /// </summary>
        /// <typeparam name="T">The type of expected object</typeparam>
        /// <param name="serviceEndpoint">The full URL of the service endpoint</param>
        /// <param name="folder">The XML template folder</param>
        /// <param name="xmlTemplate">The XML template name</param>
        /// <param name="replacements">Any parameters to pass as replacements in the XML template</param>
        /// <param name="languageCode">An optional language code to include in the request options for context-aware authentication and logging.</param>
        /// <param name="ct">An optional cancellation token</param>
        /// <returns>A SOAP response</returns>
        Task<SoapResponse<T>> MakeRequestAsync<T>(Uri serviceEndpoint, string folder, string xmlTemplate, Dictionary<string, string>? replacements = null, string? languageCode = null, CancellationToken ct = default) where T : class;

        /// <summary>
        /// Makes a SOAP request with a given service and XML SOAP request and serialises the response as an object
        /// </summary>
        /// <typeparam name="T">The type of expected object</typeparam>
        /// <param name="serviceType">The SOAP service to call</param>
        /// <param name="xmlRequest">The raw SOAP XML request</param>
        /// <param name="languageCode">An optional language code to include in the request options for context-aware authentication and logging.</param>
        /// <param name="ct">An optional cancellation token</param>
        /// <returns>A SOAP response</returns>
        Task<SoapResponse<T>> MakeRequestAsync<T>(ServiceType serviceType, string xmlRequest, string? languageCode = null, CancellationToken ct = default) where T : class;
    }
}