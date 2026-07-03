using System.Net;
using System.Text;
using System.Web;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Constants;
using Ph.Ats.WorkdayDirect.Soap.Models;

namespace Ph.Ats.WorkdayDirect.Soap
{
    /// <summary>
    /// Used to make SOAP requests to Workday services.
    /// </summary>
    public sealed class WorkdaySoapClient : ISoapClient
    {
        private readonly HttpClient client;
        private readonly IXmlTemplateLoader xmlTemplateLoader;
        private readonly IOptions<WorkdayConfig> config;
        private readonly ILogger<WorkdaySoapClient> logger;
        private const string SoapEnvelopeNamespace = "http://schemas.xmlsoap.org/soap/envelope/";

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkdaySoapClient"/> class.
        /// </summary>
        public WorkdaySoapClient(HttpClient httpClient, IXmlTemplateLoader templateLoader, IOptions<WorkdayConfig> config, ILogger<WorkdaySoapClient> logger)
        {
            this.client = httpClient;
            this.xmlTemplateLoader = templateLoader;
            this.config = config;
            this.logger = logger;
        }


        /// <summary>
        /// Asynchronously makes a SOAP request to the specified Workday service.
        /// </summary>
        /// <typeparam name="T">The type of the SOAP response body to deserialize into.</typeparam>
        /// <param name="serviceType">The type of the Workday service to target.</param>
        /// <param name="xmlTemplate">The name of the XML template file to use for the request payload (e.g., "GetWorkers.xml").</param>
        /// <param name="replacements">An optional dictionary of key-value pairs to replace placeholders in the XML template.</param>
        /// <param name="ct">An optional <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation, containing the SOAP response.</returns>
        /// <exception cref="ArgumentException">Thrown when the <paramref name="serviceType"/> does not have a corresponding XML template folder or SOAP endpoint defined.</exception>
        public async Task<SoapResponse<T>> MakeRequestAsync<T>(ServiceType serviceType, string xmlTemplate, Dictionary<string, string>? replacements = null, string? languageCode = null, CancellationToken ct = default) where T : class
        {
            if (!ServiceTypeResolver.TryGetFolderForService(serviceType, out var folderName))
            {
                logger.LogError("Workday: Could not find an XML template folder for Service type {ServiceType}.", serviceType);
                throw new ArgumentException($"Could not find an XML template folder for Service type {serviceType}.", nameof(serviceType));
            }

            if (!ServiceTypeResolver.TryGetEndpointForService(serviceType, config.Value, out var serviceEndpoint))
            {
                logger.LogError("Workday: Could not find a SOAP endpoint for Service type {ServiceType}.", serviceType);
                throw new ArgumentException($"Could not find a SOAP endpoint for Service type {serviceType}.", nameof(serviceType));
            }

            // Re-use the overload below after preparing the XML payload
            return await MakeRequestAsync<T>(serviceEndpoint, folderName, xmlTemplate, replacements, languageCode, ct);
        }

        /// <summary>
        /// Asynchronously makes a SOAP request to a specified endpoint using a given XML template.
        /// This method handles the loading and preparation of the XML payload,
        /// execution of the HTTP request, and initial processing of the SOAP response.
        /// </summary>
        /// <typeparam name="T">The type of the SOAP response body to deserialize into.</typeparam>
        /// <param name="serviceEndpoint">The <see cref="Uri"/> of the SOAP service endpoint.</param>
        /// <param name="folder">The name of the folder where the XML template is located.</param>
        /// <param name="xmlTemplate">The name of the XML template file (e.g., "GetWorkers.xml") to use for the request payload.</param>
        /// <param name="replacements">An optional dictionary of key-value pairs to replace placeholders within the XML template.</param>
        /// <param name="ct">An optional <see cref="CancellationToken"/> to observe while waiting for the task to complete, allowing the operation to be cancelled.</param>
        /// <param name="languageCode">An optional language code to include in the request options for context-aware authentication and logging.</param>
        /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation, containing a <see cref="SoapResponse{T}"/> object with the deserialized response or error details.</returns>
        public async Task<SoapResponse<T>> MakeRequestAsync<T>(Uri serviceEndpoint, string folder, string xmlTemplate, Dictionary<string, string>? replacements = null, string? languageCode = null, CancellationToken ct = default) where T : class
        {
            // Response container populated throughout the pipeline
            var response = new SoapResponse<T>
            {
                Endpoint = serviceEndpoint,
                XmlTemplatePath = xmlTemplate
            };

            try
            {
                // Log request start
                string replacementsLog = replacements != null && replacements.Count > 0
                    ? string.Join(", ",
                        replacements.Select(kvp =>
                            $"{kvp.Key}={HttpUtility.HtmlEncode(kvp.Value)}"))
                    : "none";

                logger.LogDebug("Workday SOAP request to {Endpoint} started for type {Model} using template {TemplatePath} with params {Params}", serviceEndpoint, typeof(T).Name, xmlTemplate, replacementsLog);

                // Load template & apply replacements
                string xmlRequestContent = await LoadAndPrepareXmlAsync(folder, xmlTemplate, replacements, ct);

                // Execute request & parse response
                await ExecuteSoapRequestAsync(serviceEndpoint, xmlRequestContent, response, languageCode, ct);
            }
            catch (FileNotFoundException ex)
            {
                logger.LogError(ex, "Unable to find the XML template {Template} when calling {Endpoint}.", xmlTemplate, serviceEndpoint);

                response.StatusCode = HttpStatusCode.InternalServerError;
                response.Error = new SoapError
                {
                    Code = "FileNotFound",
                    Fault = $"Unable to find the XML template {xmlTemplate} when calling {serviceEndpoint}",
                    Message = ex.Message,
                    RawContent = ex.ToString()
                };
            }
            catch (OperationCanceledException ex) when (ct.IsCancellationRequested)
            {
                // Cancellation happened while loading template
                logger.LogWarning(ex, "SOAP request preparation was cancelled for {Endpoint}.", serviceEndpoint);

                response.StatusCode = HttpStatusCode.RequestTimeout;
                response.Error = new SoapError
                {
                    Code = "RequestCancelled",
                    Fault = "SOAP request cancelled during template preparation.",
                    Message = ex.Message
                };
            }
            catch (Exception ex)
            {
                // Other unexpected failures during template load
                logger.LogError(ex, "An unexpected error occurred while preparing the SOAP request to {Endpoint}.", serviceEndpoint);

                response.StatusCode = HttpStatusCode.InternalServerError;
                response.Error = new SoapError
                {
                    Code = "UnexpectedError",
                    Fault = "An unexpected error occurred while preparing the SOAP request.",
                    Message = ex.Message,
                    RawContent = ex.ToString()
                };
            }

            return response;
        }

        /// <summary>
        /// Makes a SOAP request where the caller already has a fully-formed XML request body.
        /// </summary>
        /// <typeparam name="T">Expected CLR type to deserialize the SOAP payload into.</typeparam>
        /// <param name="serviceType">Workday service to call (only used to resolve the endpoint).</param>
        /// <param name="xmlRequest">A fully-formed, ready-to-send XML request body.</param>
        /// <param name="languageCode">An optional language code to include in the request options for context-aware authentication and logging.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A populated <see cref="SoapResponse{T}"/> with raw XML, deserialized data or error details.</returns>
        public async Task<SoapResponse<T>> MakeRequestAsync<T>(ServiceType serviceType, string xmlRequest, string? languageCode, CancellationToken ct = default) where T : class
        {
            if (!ServiceTypeResolver.TryGetEndpointForService(serviceType, config.Value, out var serviceEndpoint))
            {
                logger.LogError("Workday: Could not find a SOAP endpoint for Service type {ServiceType}.", serviceType);
                throw new ArgumentException($"Could not find a SOAP endpoint for Service type {serviceType}.", nameof(serviceType));
            }

            var response = new SoapResponse<T>
            {
                Endpoint = serviceEndpoint,
                XmlTemplatePath = string.Empty // No template – caller supplied XML directly
            };

            logger.LogInformation("Workday SOAP request to {Endpoint} started for type {Model} using provided XML request.", serviceEndpoint, typeof(T).Name);

            await ExecuteSoapRequestAsync(serviceEndpoint, xmlRequest, response, languageCode, ct);

            return response;
        }

        #region Private Methods

        /// <summary>
        /// Core routine that actually sends the HTTP POST and performs all common
        /// response handling (status capture, raw XML capture, success/error deserialization).
        /// Shared by both public entry-points to stay DRY.
        /// </summary>
        private async Task ExecuteSoapRequestAsync<T>(Uri serviceEndpoint, string xmlRequestContent, SoapResponse<T> response, string? languageCode, CancellationToken ct) where T : class
        {
            HttpResponseMessage? httpResponse = null;

            try
            {
                // Capture request body for diagnostics
                response.XmlRequest = HttpUtility.HtmlEncode(xmlRequestContent);

                // Send
                httpResponse = await SendSoapPostHttpRequestAsync(serviceEndpoint, xmlRequestContent, languageCode, ct);

                response.StatusCode = httpResponse.StatusCode;

                // Raw response text (for logs & fault parsing)
                response.XmlResponse = await httpResponse.Content.ReadAsStringAsync(ct);

                logger.LogInformation("Workday: Received HTTP response {Status} ({StatusCode}) from {Endpoint}", response.StatusCode, (int)response.StatusCode, serviceEndpoint);
                logger.LogDebug("Raw HTTP response:\n{XmlResponse}", response.XmlResponse);

                // Handle
                if (httpResponse.IsSuccessStatusCode)
                {
                    await ParseSuccessfulHttpResponseAsync(httpResponse, response, ct);
                }
                else
                {
                    await ParseNonSuccessHttpResponseAsync(httpResponse, response);
                }
            }
            catch (HttpRequestException ex)
            {
                logger.LogError(ex, "HTTP request to {Endpoint} failed. Possible network/DNS issue. Raw request:\n{XmlRequest}", serviceEndpoint, xmlRequestContent);

                response.StatusCode = httpResponse?.StatusCode ?? HttpStatusCode.ServiceUnavailable;
                response.Error = new SoapError
                {
                    Code = "HttpRequestFailed",
                    Fault = "Network or HTTP connection error.",
                    Message = ex.Message,
                    RawContent = ex.ToString()
                };
            }
            catch (OperationCanceledException ex) when (ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "SOAP request to {Endpoint} was cancelled.", serviceEndpoint);

                response.StatusCode = HttpStatusCode.RequestTimeout;
                response.Error = new SoapError
                {
                    Code = "RequestCancelled",
                    Fault = "SOAP request cancelled.",
                    Message = ex.Message
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An unexpected critical error occurred during SOAP request to {Endpoint}. Raw request:\n{XmlRequest}", serviceEndpoint, xmlRequestContent);

                response.StatusCode = HttpStatusCode.InternalServerError;
                response.Error = new SoapError
                {
                    Code = "UnexpectedError",
                    Fault = "An unexpected error occurred.",
                    Message = ex.Message,
                    RawContent = ex.ToString()
                };
            }
        }

        /// <summary>
        /// Loads the XML template from the specified folder and applies any placeholder replacements.
        /// </summary>
        private async Task<string> LoadAndPrepareXmlAsync(string folder, string xmlTemplate, Dictionary<string, string>? replacements, CancellationToken ct)
        {
            // Load raw template
            string xml = await xmlTemplateLoader.LoadXmlTemplateAsync(folder, xmlTemplate, ct);

            logger.LogDebug("Loaded XML template '{TemplatePath}'.", xmlTemplate);

            // Apply placeholder replacements
            string processed = ProcessReplacementsInXmlTemplate(xml, replacements);

            logger.LogDebug("Processed XML request:\n{XmlRequest}", processed);

            return processed;
        }

        /// <summary>
        /// Sends a SOAP HTTP POST request to the specified service endpoint with the provided XML content.
        /// </summary>
        /// <param name="serviceEndpoint">The endpoint</param>
        /// <param name="xmlRequestContent">The SOAP XML request</param>
        /// <param name="languageCode">Optional language code to include in the request options for context-aware authentication</param>
        /// <param name="ct">Optional cancellation token</param>
        /// <returns>A response</returns>
        private async Task<HttpResponseMessage> SendSoapPostHttpRequestAsync(Uri serviceEndpoint, string xmlRequestContent, string? languageCode, CancellationToken ct)
        {
            // Instead of client.PostAsync, we build the message to attach Options
            using var request = new HttpRequestMessage(HttpMethod.Post, serviceEndpoint)
            {
                Content = new StringContent(xmlRequestContent, Encoding.UTF8, "text/xml")
            };

            // Inject the Context!
            if (!string.IsNullOrEmpty(languageCode))
            {
                request.Options.Set(WorkdayRequestOptions.LanguageCode, languageCode);
            }

            return await client.SendAsync(request, ct);
        }

        // Parse Helpers

        /// <summary>
        /// Parses a successful HTTP response containing a SOAP message and deserializes its content into the specified data model.
        /// </summary>
        /// <remarks>This method processes the SOAP response body contained in the HTTP response. If the
        /// response contains a SOAP fault, it is deserialized and logged as an error. If the response contains valid
        /// data, it is deserialized into the specified data model type <typeparamref name="T"/>. Any XML parsing or
        /// deserialization errors are captured and logged, and the <paramref name="response"/> object is updated with
        /// appropriate error details.</remarks>
        /// <typeparam name="T">The type of the data model to deserialize the SOAP response into. Must be a reference type.</typeparam>
        /// <param name="httpResponse">The HTTP response message to parse. Must represent a successful HTTP status code (2xx).</param>
        /// <param name="response">The <see cref="SoapResponse{T}"/> object to populate with the deserialized data or error information.</param>
        /// <param name="ct">A <see cref="CancellationToken"/> to observe while awaiting asynchronous operations.</param>
        private async Task ParseSuccessfulHttpResponseAsync<T>(HttpResponseMessage httpResponse, SoapResponse<T> response, CancellationToken ct) where T : class
        {
            logger.LogInformation("Workday SOAP: HTTP response is successful ({Status}). Attempting to deserialize SOAP response body for {Model}.", httpResponse.StatusCode, typeof(T).Name);

            try
            {
                using var stream = await httpResponse.Content.ReadAsStreamAsync(ct);
                using var xr = XmlReader.Create(stream, new XmlReaderSettings { Async = true });

                // Position at first element inside <Body>
                await xr.MoveToContentAsync();
                ValidateSoapEnvelopeAndAdvanceToBody(xr, response.Endpoint);

                // Fault?
                if (xr.IsStartElement("Fault", SoapEnvelopeNamespace))
                {
                    logger.LogWarning("HTTP 2xx response contains a SOAP Fault from {Endpoint}. Deserializing as error.", response.Endpoint);

                    await DeserializeSoapFaultAsync(response);
                }
                else
                {
                    // Data
                    var serializer = new XmlSerializer(typeof(T));
                    response.Data = (T?)serializer.Deserialize(xr);

                    if (response.Data == null)
                    {
                        logger.LogWarning("Workday SOAP: Deserialized data for {Model} from {Endpoint} is null.", typeof(T).Name, response.Endpoint);
                    }
                    else
                    {
                        logger.LogDebug("Workday SOAP: Successfully deserialized SOAP response for {Model}", typeof(T).Name);
                    }
                }
            }
            catch (XmlException ex)
            {
                logger.LogError(ex, "XML parsing error during deserialization of SOAP response from {Endpoint}. {Message}", response.Endpoint, ex.Message);

                response.Error = new SoapError
                {
                    Code = "XmlParsingError",
                    Fault = "Failed to parse XML response.",
                    Message = ex.Message,
                    RawContent = response.XmlResponse
                };
            }
            catch (InvalidOperationException ex) when (ex.InnerException is XmlException || ex.InnerException is NotSupportedException)
            {
                string message = ex.Message;

                if (ex.InnerException != null && ex.InnerException.Message != null)
                {
                    message += $" : {HttpUtility.HtmlEncode(ex.InnerException.Message)}";
                }

                logger.LogError(ex, "Workday SOAP response deserialization error for {Model} from {Endpoint}. Likely XML schema mismatch. {Message}", typeof(T).Name, response.Endpoint, message);

                response.Error = new SoapError
                {
                    Code = "DeserializationError",
                    Fault = "Failed to deserialize SOAP response data.",
                    Message = message,
                    RawContent = response.XmlResponse
                };
            }
            catch (Exception ex)
            {
                string message = ex.Message;

                if (ex.InnerException != null && ex.InnerException.Message != null)
                {
                    message += $" : {HttpUtility.HtmlEncode(ex.InnerException.Message)}";
                }

                logger.LogError(ex, "An unexpected error occurred during SOAP response deserialization for {Model} from {Endpoint}. {Message}", typeof(T).Name, response.Endpoint, message);

                response.Error = new SoapError
                {
                    Code = "UnexpectedDeserializationError",
                    Fault = "An unexpected error occurred during deserialization.",
                    Message = message,
                    RawContent = response.XmlResponse
                };
            }
        }

        /// <summary>
        /// Handles non-successful HTTP responses by logging the error, parsing SOAP faults if applicable,  and
        /// populating the <see cref="SoapResponse{T}.Error"/> property with detailed error information.
        /// </summary>
        /// <remarks>If the HTTP status code is <see cref="HttpStatusCode.InternalServerError"/>, the
        /// method attempts to  parse the response content as a SOAP fault. If parsing fails, an error is logged and a
        /// generic  error is assigned to the <paramref name="response"/>. For other non-success status codes, the 
        /// method logs the error and assigns a generic HTTP error to the <paramref name="response"/>.</remarks>
        /// <typeparam name="T">The type of the SOAP response payload.</typeparam>
        /// <param name="httpResponse">The HTTP response message that returned a non-success status code.</param>
        /// <param name="response">The SOAP response object to populate with error details.</param>
        /// <returns></returns>
        private async Task ParseNonSuccessHttpResponseAsync<T>(HttpResponseMessage httpResponse, SoapResponse<T> response) where T : class
        {
            logger.LogWarning("HTTP request to {Endpoint} returned non-successful status code: {StatusCode} ({ReasonPhrase}).", response.Endpoint, (int)response.StatusCode, httpResponse.ReasonPhrase);

            if (response.StatusCode == HttpStatusCode.InternalServerError)
            {
                try
                {
                    await DeserializeSoapFaultAsync(response);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to parse SOAP Fault from HTTP 500 response for {Endpoint}. Raw content:\n{RawContent}", response.Endpoint, response.XmlResponse);

                    response.Error = new SoapError
                    {
                        Code = ((int)response.StatusCode).ToString(),
                        Fault = "Failed to parse SOAP Fault.",
                        Message = ex.Message,
                        RawContent = response.XmlResponse
                    };
                }
            }
            else
            {
                response.Error = new SoapError
                {
                    Code = ((int)response.StatusCode).ToString(),
                    Fault = httpResponse.ReasonPhrase ?? "Unknown HTTP Error",
                    Message = $"HTTP request failed with status code: {(int)response.StatusCode} ({httpResponse.ReasonPhrase}).",
                    RawContent = response.XmlResponse
                };

                logger.LogError("SOAP HTTP Error ({StatusCode}) from {Endpoint}: {ReasonPhrase}. Raw content:\n{RawContent}", (int)response.StatusCode, response.Endpoint, httpResponse.ReasonPhrase, response.XmlResponse);
            }
        }

        /// <summary>
        /// Validates that the XML stream contains a SOAP envelope with a body element and advances the reader to the body content.
        /// </summary>
        /// <remarks>This method ensures that the XML stream conforms to the expected SOAP structure by
        /// verifying the presence of the "Envelope"  and "Body" elements within the specified SOAP namespace. If the
        /// structure is invalid, an exception is thrown, and a warning  is logged with details about the issue and the
        /// endpoint.</remarks>
        /// <param name="xr">The <see cref="XmlReader"/> positioned at the start of the XML stream to validate.</param>
        /// <param name="endpoint">The <see cref="Uri"/> of the endpoint from which the SOAP message was received, used for logging purposes.</param>
        /// <exception cref="XmlException">Thrown if the SOAP envelope or body element is not found in the XML stream.</exception>
        private void ValidateSoapEnvelopeAndAdvanceToBody(XmlReader xr, Uri endpoint)
        {
            if (xr.IsStartElement("Envelope", SoapEnvelopeNamespace))
            {
                xr.ReadStartElement(); // Envelope

                if (xr.IsStartElement("Body", SoapEnvelopeNamespace))
                {
                    xr.ReadStartElement("Body", SoapEnvelopeNamespace);
                }
                else
                {
                    logger.LogWarning("Workday SOAP Envelope found but Body element not found with namespace '{Namespace}' for {Endpoint}.", SoapEnvelopeNamespace, endpoint);
                    throw new XmlException("SOAP Body element not found.");
                }
            }
            else
            {
                logger.LogWarning("Workday SOAP Envelope element not found with namespace '{Namespace}' in response from {Endpoint}.", SoapEnvelopeNamespace, endpoint);
                throw new XmlException("SOAP Envelope element not found.");
            }
        }

        /// <summary>
        /// Deserializes a SOAP fault from the provided SOAP response and populates the error details in the response
        /// object.
        /// </summary>
        /// <remarks>This method attempts to parse the SOAP fault from the XML response using the expected
        /// SOAP fault structure. If the fault structure is valid, detailed error information such as fault code, fault
        /// string, and validation error details will be extracted and logged. If the fault structure is invalid or
        /// cannot be parsed, a generic error is logged and assigned to the response.</remarks>
        /// <typeparam name="T">The type of the response payload associated with the SOAP response.</typeparam>
        /// <param name="response">The <see cref="SoapResponse{T}"/> object containing the XML response to be deserialized. The <see
        /// cref="SoapResponse{T}.Error"/> property will be populated with the parsed fault details if a SOAP fault is
        /// detected.</param>
        /// <returns></returns>
        private Task DeserializeSoapFaultAsync<T>(SoapResponse<T> response) where T : class
        {
            var errorSerializer = new XmlSerializer(typeof(Models.Errors.Envelope));

            using var errorStream = new MemoryStream(Encoding.UTF8.GetBytes(response.XmlResponse ?? string.Empty));
            using var xr = XmlReader.Create(errorStream, new XmlReaderSettings { Async = true });

            var errorEnvelope = (Models.Errors.Envelope?)errorSerializer.Deserialize(xr);

            if (errorEnvelope?.Body?.Fault != null)
            {
                var validationErrors = errorEnvelope.Body.Fault.Detail?.Validation_Fault?.Validation_Error ?? [];
                var validationMessages = validationErrors
                    .Select(x => x.Message)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                var firstValidationError = validationErrors.FirstOrDefault();

                response.Error = new SoapError
                {
                    Code = errorEnvelope.Body.Fault.FaultCode,
                    Fault = errorEnvelope.Body.Fault.FaultString,
                    Message = validationMessages.FirstOrDefault() ?? errorEnvelope.Body.Fault.FaultString ?? errorEnvelope.Body.Fault.FaultCode,
                    Detail = firstValidationError?.Detail_Message,
                    XPath = firstValidationError?.Xpath,
                    ValidationMessages = validationMessages,
                    RawContent = response.XmlResponse
                };

                logger.LogError("Workday SOAP Fault detected: Code={Code}, Fault={Fault}, Message={Message}", response.Error.Code, response.Error.Fault, response.Error.Message);
            }
            else
            {
                response.Error = new SoapError
                {
                    Code = "UnknownFault",
                    Fault = "Failed to parse SOAP Fault.",
                    Message = "SOAP Fault structure not as expected.",
                    RawContent = response.XmlResponse
                };

                logger.LogError("SOAP Fault detected but could not be parsed. Raw content:\n{RawContent}", response.XmlResponse);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Replaces placeholders in the form <c>{{Key}}</c> within the provided XML.
        /// Values are HTML-encoded.
        /// </summary>
        public string ProcessReplacementsInXmlTemplate(string xml, Dictionary<string, string>? replacements = null)
        {
            if (replacements != null)
            {
                foreach (var replacement in replacements)
                {
                    xml = xml.Replace(
                        "{{" + replacement.Key.Trim() + "}}",
                        HttpUtility.HtmlEncode(replacement.Value));
                }
            }

            return xml;
        }
    }

    #endregion Private Methods
}
