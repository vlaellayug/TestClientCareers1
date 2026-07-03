using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using System.Xml.Serialization;
using Microsoft.Extensions.Logging;
using Ph.Ats.WorkdayDirect.Constants;
using Ph.Ats.WorkdayDirect.Rest.Models.Report;
using Polly.Timeout;

namespace Ph.Ats.WorkdayDirect.Rest
{
    /// <summary>
    /// We mostly use SOAP but for things like RaaS reports we use REST
    /// </summary>
    public sealed class WorkdayRestClient : IWorkdayRestClient
    {
        private readonly HttpClient client;
        private readonly ILogger<WorkdayRestClient> logger;

        public WorkdayRestClient(HttpClient client, ILogger<WorkdayRestClient> logger)
        {
            this.client = client;
            this.logger = logger;
            this.JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        }

        public JsonSerializerOptions JsonOptions { get; private set; }

        /// <summary>
        /// Performs a GET request and deserializes the JSON response.
        /// </summary>
        public async Task<RestResponse<T>> GetJson<T>(Uri endpoint, IDictionary<string, string?>? queryParams = null, string? languageCode = null, CancellationToken cancellationToken = default) where T : class
        {
            var uri = AppendQuery(endpoint, queryParams);

            // Using 'using' ensures the request is disposed after SendRequestAsync completes
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrEmpty(languageCode))
            {
                request.Options.Set(WorkdayRequestOptions.LanguageCode, languageCode);
            }

            return await SendRequestAsync<T>(uri, request, DeserializeJson<T>, cancellationToken);
        }

        /// <summary>
        /// Performs a GET request and deserializes the XML response.
        /// </summary>
        public async Task<RestResponse<T>> GetXml<T>(Uri endpoint, string? languageCode = null, string? xmlNamespace = null, CancellationToken cancellationToken = default) where T : class
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));

            if (!string.IsNullOrEmpty(languageCode))
            {
                request.Options.Set(WorkdayRequestOptions.LanguageCode, languageCode);
            }

            return await SendRequestAsync<T>(endpoint, request, (response, ct) => DeserializeXml<T>(response, xmlNamespace, ct), cancellationToken);
        }

        /// <summary>
        /// Performs a POST with a raw JSON payload and deserializes a JSON response.
        /// </summary>
        public async Task<RestResponse<TResponse>> PostJson<TResponse>(Uri endpoint, string rawJson, string? languageCode = null, CancellationToken cancellationToken = default)
            where TResponse : class
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(rawJson, Encoding.UTF8, "application/json")
            };
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrEmpty(languageCode))
            {
                request.Options.Set(WorkdayRequestOptions.LanguageCode, languageCode);
            }

            return await SendRequestAsync<TResponse>(endpoint, request, DeserializeJson<TResponse>, cancellationToken);
        }

        /// <summary>
        /// Performs a POST with a DTO that will be serialized to JSON, and deserializes a JSON response.
        /// </summary>
        public async Task<RestResponse<TResponse>> PostJson<TResponse, TRequest>(Uri endpoint, TRequest body, string? languageCode = null, CancellationToken cancellationToken = default)
            where TResponse : class
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(body, options: this.JsonOptions)
            };
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrEmpty(languageCode))
            {
                request.Options.Set(WorkdayRequestOptions.LanguageCode, languageCode);
            }

            return await SendRequestAsync<TResponse>(endpoint, request, DeserializeJson<TResponse>, cancellationToken);
        }

        /// <summary>
        /// A generic, private method to handle the common logic of sending a request and processing the response.
        /// </summary>
        /// <param name="endpoint">The URI of the request.</param>
        /// <param name="request">The pre-configured HttpRequestMessage.</param>
        /// <param name="deserializer">A function that takes the HttpResponseMessage and returns the deserialized object.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        private async Task<RestResponse<T>> SendRequestAsync<T>(Uri endpoint, HttpRequestMessage request,
            Func<HttpResponseMessage, CancellationToken, Task<(T? data, string? error, string? errorContent)>> deserializer,
            CancellationToken cancellationToken) where T : class
        {
            var restResponse = new RestResponse<T> { Endpoint = endpoint };
            HttpResponseMessage? response = null;

            logger.LogInformation("Workday REST request to {Endpoint} started for {Model}", endpoint, typeof(T).Name);

            try
            {
                response = await this.client.SendAsync(request, cancellationToken);
                restResponse.StatusCode = response.StatusCode;
                restResponse.IsSuccessStatusCode = response.IsSuccessStatusCode;

                if (response.IsSuccessStatusCode)
                {
                    var (data, error, errorContent) = await deserializer(response, cancellationToken);
                    if (error != null)
                    {
                        restResponse.Error = error;
                        restResponse.ErrorContent = errorContent;
                        logger.LogError("Workday REST: Failed to deserialize response from {Endpoint} to {Model}. Details: {Error}", endpoint, typeof(T).Name, errorContent);
                    }
                    else
                    {
                        restResponse.Data = data;
                        restResponse.HasData = data != null;
                        logger.LogInformation("Workday REST request to {Endpoint} completed successfully for {Model}", endpoint, typeof(T).Name);
                    }
                }
                else
                {
                    restResponse.Error = $"Request failed with status code {response.StatusCode} ({response.ReasonPhrase})";
                    restResponse.ErrorContent = await response.Content.ReadAsStringAsync(cancellationToken);

                    var statusCode = (int)response.StatusCode;
                    var isPhoneValidation = endpoint.AbsolutePath.Contains("/phoneValidation", StringComparison.OrdinalIgnoreCase);

                    if (statusCode == 400 && isPhoneValidation)
                    {
                        // expected “invalid phone” result – don’t log as error
                        logger.LogDebug("Workday phone validation returned 400 for {Endpoint}. Treating as expected validation failure.", endpoint);
                        return restResponse;
                    }

                    if (statusCode >= 500)
                    {
                        logger.LogError("Workday REST request to {Endpoint} failed with status code {StatusCode}. Error: {ErrorContent}", endpoint, response.StatusCode, restResponse.ErrorContent);
                    }
                    else if (statusCode >= 400)
                    {
                        logger.LogWarning("Workday REST request to {Endpoint} returned client error {StatusCode}. Error: {ErrorContent}", endpoint, response.StatusCode, restResponse.ErrorContent);
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Caller (e.g. RequestAborted) cancelled the operation. No need to log.
                restResponse.StatusCode = HttpStatusCode.RequestTimeout;
                restResponse.Error = "Request was cancelled by caller";
            }
            catch (OperationCanceledException oce)
            {
                // Most likely HttpClient.Timeout or some other internal cancellation.
                restResponse.StatusCode = HttpStatusCode.RequestTimeout;
                restResponse.Error = "Request timed out or was cancelled by the HTTP client";
                logger.LogWarning(oce, "Workday REST request to {Endpoint} timed out or was cancelled by the HTTP pipeline", endpoint);
            }
            catch (TimeoutRejectedException tre) // Polly timeout
            {
                restResponse.StatusCode = HttpStatusCode.RequestTimeout;
                restResponse.Error = "Request timed out";
                logger.LogWarning(tre, "Workday REST request to {Endpoint} timed out (Polly timeout policy)", endpoint);
            }
            catch (HttpRequestException ex)
            {
                restResponse.StatusCode = response?.StatusCode ?? HttpStatusCode.ServiceUnavailable;
                restResponse.Error = $"Workday REST request failed: {ex.Message}";
                logger.LogError(ex, "Workday REST request to {Endpoint} failed", endpoint);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Workday REST request: An unexpected error occurred during the HTTP request to {Endpoint}", endpoint);
                restResponse.StatusCode = response?.StatusCode ?? HttpStatusCode.InternalServerError;
                restResponse.Error = "An unexpected error occurred during the request.";
                restResponse.ErrorContent = ex.Message;
            }

            return restResponse;
        }

        /// <summary>
        /// Deserializes JSON content from an HTTP response.
        /// </summary>
        private async Task<(T? data, string? error, string? errorContent)> DeserializeJson<T>(HttpResponseMessage response, CancellationToken cancellationToken) where T : class
        {
            try
            {
                // Use the configured serializer options for consistency
                var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                var data = await JsonSerializer.DeserializeAsync<T>(contentStream, this.JsonOptions, cancellationToken);
                return (data, null, null);
            }
            catch (JsonException ex)
            {
                return (null, $"Failed to deserialize JSON response: {ex.Message}", await response.Content.ReadAsStringAsync(cancellationToken));
            }
        }

        /// <summary>
        /// Asynchronously deserializes the XML content from an <see cref="HttpResponseMessage"/> into an object of type <typeparamref name="T"/>.
        /// This method handles potential XML namespace discrepancies and provides detailed error information upon failure.
        /// </summary>
        /// <typeparam name="T">The target type to deserialize the XML into. Must be a reference type.</typeparam>
        /// <param name="response">The <see cref="HttpResponseMessage"/> containing the XML content to be deserialized.</param>
        /// <param name="xmlNamespace">
        /// An optional XML namespace string. If provided, the XML content will be normalized to use this namespace,
        /// which is crucial for <see cref="XmlSerializer"/> to correctly map XML elements to .NET object properties
        /// when the incoming XML's namespace might be missing or different from what the <typeparamref name="T"/> type expects.
        /// </param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the operation to complete.</param>
        /// <returns>
        /// A tuple containing:
        /// <list type="bullet">
        ///     <item><term><c>data</c></term><description>The deserialized object of type <typeparamref name="T"/> if successful, otherwise <c>null</c>.</description></item>
        ///     <item><term><c>error</c></term><description>A descriptive error message if deserialization fails, otherwise <c>null</c>.</description></item>
        ///     <item><term><c>errorContent</c></term><description>The raw XML content that caused the deserialization error, useful for debugging, otherwise <c>null</c>.</description></item>
        /// </list>
        /// </returns>
        private static async Task<(T? data, string? error, string? errorContent)> DeserializeXml<T>(HttpResponseMessage response, string? xmlNamespace, CancellationToken cancellationToken) where T : class
        {
            try
            {
                // Initialize XmlSerializer for the target type T. This serializer is used to convert XML into a .NET object.
                var serializer = new XmlSerializer(typeof(T));
                // Read the entire content of the HTTP response as a string, which is expected to be XML.
                var xml = await response.Content.ReadAsStringAsync(cancellationToken);
                // Normalize the XML content's namespace. This step is critical because XmlSerializer is sensitive to namespaces;
                // if the XML's namespace doesn't match the type T's expected namespace (or if T expects a namespace and the XML doesn't have one),
                // deserialization will fail. This function adjusts the XML to ensure compatibility.
                var normalizedXml = NormalizeXmlNamespace<T>(xml, xmlNamespace);

                // Use a StringReader to provide the XML string to the XmlSerializer.Deserialize method.
                // 'using' ensures the reader is properly disposed after use.
                using var reader = new StringReader(normalizedXml);
                // Perform the actual deserialization from the XML string into an object of type T.
                var data = (T?)serializer.Deserialize(reader);
                // If deserialization is successful, return the data and null for error fields.
                return (data, null, null);
            }
            // XmlSerializer typically throws an InvalidOperationException when it encounters issues during deserialization,
            // such as malformed XML, unexpected elements, or namespace mismatches that couldn't be resolved.
            catch (InvalidOperationException ex)
            {
                // In case of a deserialization error, capture the exception message and the original XML content
                // to provide comprehensive debugging information. The raw content is useful for understanding
                // exactly what XML caused the failure.
                return (null, $"Failed to deserialize XML response: {ex.Message}", await response.Content.ReadAsStringAsync(cancellationToken));
            }
        }

        /// <summary>
        /// Normalizes the XML namespace for a given XML string.
        /// This method is specifically designed to handle the transformation of XML for the QuestionnairesReport type, changing a specified source namespace to a target namespace defined in Models.Report.Constants.Namespace.
        /// </summary>
        /// <typeparam name="T">The type of the object, constrained to be a class. Used for type checking.</typeparam>
        /// <param name="xml">The XML string to normalize.</param>
        /// <param name="xmlNamespace">The source XML namespace to replace. If null, empty, or matches the target namespace, the original XML is returned.</param>
        /// <returns>The XML string with the namespace normalized, or the original XML if no normalization is needed.</returns>
        private static readonly Dictionary<Type, string> NamespaceTargets = new()
        {
            [typeof(QuestionnairesReport)] = Models.Report.Constants.Namespace,
            [typeof(Models.Report.JobPostingSupplementary.JobPostingSupplementaryReport)] = Models.Report.JobPostingSupplementary.Constants.Namespace,
        };

        private static string NormalizeXmlNamespace<T>(string xml, string? xmlNamespace) where T : class
        {
            // Early exit if the type isn't a known report type, or if the source namespace is null/empty/whitespace,
            // or if the source namespace is already the target namespace.
            if (!NamespaceTargets.TryGetValue(typeof(T), out var targetNs)
                || string.IsNullOrWhiteSpace(xmlNamespace)
                || string.Equals(xmlNamespace, targetNs, StringComparison.Ordinal))
            {
                return xml;
            }

            // Get XNamespace objects for the source and target namespaces.
            var sourceNamespace = XNamespace.Get(xmlNamespace);
            var targetNamespace = XNamespace.Get(targetNs);

            // Parse the XML string, preserving whitespace for accurate reconstruction.
            var document = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);

            // Iterate through all elements in the XML document, including the root and its descendants.
            foreach (var element in document.Root?.DescendantsAndSelf() ?? [])
            {
                // If the element's name is in the source namespace, rewrite it to the target namespace.
                if (element.Name.Namespace == sourceNamespace)
                {
                    element.Name = targetNamespace + element.Name.LocalName;
                }

                // Find all attributes that are not namespace declarations and belong to the source namespace.
                var attributesToRewrite = element.Attributes()
                    .Where(a => !a.IsNamespaceDeclaration && a.Name.Namespace == sourceNamespace)
                    .ToList();

                // For each attribute found, remove the old attribute and add a new one with the target namespace.
                foreach (var attribute in attributesToRewrite)
                {
                    attribute.Remove();
                    element.Add(new XAttribute(targetNamespace + attribute.Name.LocalName, attribute.Value));
                }
            }

            // Return the modified XML document as a string, with formatting disabled for a compact output.
            return document.ToString(SaveOptions.DisableFormatting);
        }

        private static Uri AppendQuery(Uri baseUri, IDictionary<string, string?>? queryParams)
        {
            if (queryParams == null || queryParams.Count == 0)
                return baseUri;

            var ub = new UriBuilder(baseUri);
            var query = System.Web.HttpUtility.ParseQueryString(ub.Query ?? string.Empty);

            foreach (var kvp in queryParams)
            {
                if (kvp.Value == null)
                    continue;
                query[kvp.Key] = kvp.Value;
            }

            ub.Query = query.ToString();
            return ub.Uri;
        }
    }
}
