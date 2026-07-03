using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.BasePackage.Extensions;

namespace Ph.Rest
{
    /// <summary>
    /// Client for making basic JSON REST HTTP requests
    /// </summary>
    public abstract class RestClientBase : IRestClient
    {
        private readonly HttpClient client;
        private readonly ILogger<RestClientBase> logger;
        private readonly IRestConfig config;
        private readonly ITokenService? tokenService;

        /// <summary>
        /// Instantiates the service
        /// </summary>
        /// <param name="httpClientFactory">The HTTP client factory used to create the <see cref="HttpClient"/></param>
        /// <param name="logger">The logging service</param>
        /// <param name="configOptions">The configuration</param>
        /// <param name="tokenService">The service to get any authorisation token (if needed)</param>
        /// <remarks>
        /// You can always remove the token service if not needed or replace it with the dummy <see cref="EmptyTokenService"/>
        /// </remarks>
        public RestClientBase(HttpClient httpClient, ILogger<RestClientBase> logger, IOptions<IRestConfig> configOptions, ITokenService? tokenService = null)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.config = configOptions.Value ?? throw new ArgumentNullException(nameof(configOptions));
            this.tokenService = tokenService;
            this.client = httpClient;
            this.client.DefaultRequestHeaders.Accept.Clear();
            this.client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json));
            this.client.AddHappydanceUserAgent();
        }

        /// <summary>
        /// Gets the underlying HTTP client
        /// </summary>
        public HttpClient Client => client;

        /// <summary>
        /// Gets the configuration
        /// </summary>
        /// <returns>The current configuration</returns>
        public IRestConfig GetConfig() => this.config;

        /// <summary>
        /// Gets or sets the JSON serialization options
        /// </summary>
        public JsonSerializerOptions JsonSerializerOptions { get; set; } = JsonSerializerOptions.Default;

        /// <summary>
        /// Makes a GET JSON request with path parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="pathParameters">The path parameters</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Get<T>(string path, bool includeJson = false, CancellationToken cancellationToken = default, params string[] pathParameters)
        {
            path = BuildUriPath(path, pathParameters);

            return await Get<T>(path, null, includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Makes a GET JSON request with path parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="pathParameters">The path parameters</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> Get<T, E>(string path, bool includeJson = false, CancellationToken cancellationToken = default, params string[] pathParameters)
        {
            path = BuildUriPath(path, pathParameters);

            return await Get<T, E>(path, null, includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Makes a GET request to the given path with query string parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="path">The full URL path</param>
        /// <param name="queryParameters">The query parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Get<T>(string path, Dictionary<string, StringValues>? queryParameters, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await Request<T>(HttpMethod.Get, path, queryParameters, includeJson, cancellationToken);
        }

        /// <summary>
        /// Makes a GET request to the given path with query string parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="path">The full URL path</param>
        /// <param name="queryParameters">The query parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        public async Task<ResponseWrapper<T, E>> Get<T, E>(string path, Dictionary<string, StringValues>? queryParameters, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await Request<T, E>(HttpMethod.Get, path, queryParameters, includeJson, cancellationToken);
        }

        /// <summary>
        /// Makes a GET request to the given path and returns the raw JSON in response.Json
        /// </summary>
        /// <param name="path">The full URL path</param>
        /// <param name="pathParameters">The query parameters</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<string>> Get(string path, CancellationToken cancellationToken = default, params string[] pathParameters)
        {
            path = BuildUriPath(path, pathParameters);
            return await Get(path, queryParameters: null, cancellationToken);
        }

        /// <summary>
        /// Makes a GET request to the given path with query string parameters and returns the raw JSON in response.Json
        /// </summary>
        /// <param name="path">The full URL path</param>
        /// <param name="queryParameters">The query parameters</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<string>> Get(string path, Dictionary<string, StringValues>? queryParameters, CancellationToken cancellationToken = default)
        {
            return await RequestRaw(HttpMethod.Get, path, queryParameters, cancellationToken);
        }

        /// <summary>
        /// Makes a "raw" JSON request
        /// </summary>
        /// <param name="method">The HTTP method</param>
        /// <param name="path">The full URL path</param>
        /// <param name="queryParameters">The query parameters</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<string>> RequestRaw(HttpMethod method, string path, Dictionary<string, StringValues>? queryParameters = null, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            using var request = new HttpRequestMessage(method, uri)
            {
                VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher
            };

            var wrapper = new ResponseWrapper<string>
            {
                RequestUrl = uri,
                JsonRequested = true
            };

            logger.LogDebug("{service} {method} API raw request to {uri}", config.ServiceName, method, uri);

            try
            {
                await SetAuthorisationToken(request, wrapper);

                using var response = await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

                await ProcessRawResponse(uri, wrapper, response, cancellationToken);
            }
            catch (OperationCanceledException ex)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }

                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.RequestTimeout;
                wrapper.ErrorMessage = $"The HTTP request to {uri} timed out.";
                logger.LogError(ex, "{service} API {method} {uri} timed out", config.ServiceName, method.Method, uri);
            }
            catch (InvalidTokenException ex)
            {
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.Unauthorized;
                wrapper.ErrorMessage = $"Error connecting to service: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri} when setting token", config.ServiceName, method.Method, uri);
            }
            catch (HttpRequestException ex)
            {
                wrapper.Success = false;
                wrapper.ErrorMessage = $"Error connecting to service: {ex.Message}";
                wrapper.StatusCode = ex.StatusCode ?? HttpStatusCode.InternalServerError;
                wrapper.StatusReason = ex.Message;
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
            }
            catch (Exception ex)
            {
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.InternalServerError;
                wrapper.ErrorMessage = $"Error retrieving the data: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
            }

            return wrapper;
        }

        /// <summary>
        /// Makes an HTTP request using the given method to a given path with query string parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="method">The HTTP Method to use eg. POST or GET</param>
        /// <param name="queryParameters">The query parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Request<T>(HttpMethod method, string path, Dictionary<string, StringValues>? queryParameters, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            var result = await Request<T, ErrorResponse>(method, path, queryParameters, includeJson, cancellationToken);

            return new ResponseWrapper<T>()
            {
                ErrorMessage = result.ErrorMessage,
                StatusCode = result.StatusCode,
                ErrorModel = result.ErrorModel,
                Json = result.Json,
                JsonRequested = result.JsonRequested,
                Model = result.Model,
                Payload = result.Payload,
                RequestUrl = result.RequestUrl,
                StatusReason = result.StatusReason,
                Success = result.Success,
                Token = result.Token,
            };
        }

        /// <summary>
        /// Makes an HTTP request using the given method to a given path with query string parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="method">The HTTP Method to use eg. POST or GET</param>
        /// <param name="queryParameters">The query parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> Request<T, E>(HttpMethod method, string path, Dictionary<string, StringValues>? queryParameters, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);
            var request = new HttpRequestMessage(method, uri)
            {
                VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher
            };

            var wrapper = new ResponseWrapper<T, E>()
            {
                RequestUrl = uri
            };

            logger.LogDebug("{service} {method} API request to {uri}", config.ServiceName, method, uri);

            try
            {
                await SetAuthorisationToken(request, wrapper);
                await SendRequest(uri, request, wrapper, includeJson, cancellationToken);
            }
            catch (OperationCanceledException ex)
            {
                // Case A: The user cancelled (browser closed, nav away)
                if (cancellationToken.IsCancellationRequested)
                {
                    // Rethrow immediately. Do not log. Do not return a wrapper. This allows the Controller/Middleware to handle the disconnect cleanly.
                    throw;
                }

                // Case B: The HttpClient timed out (User is still waiting)
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.RequestTimeout;
                wrapper.ErrorMessage = $"The HTTP request to {uri} timed out.";
                logger.LogError(ex, "{service} API {method} {uri} timed out", config.ServiceName, method.Method, uri);
            }
            catch (InvalidTokenException ex)
            {
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.Unauthorized;  // set 401
                wrapper.ErrorMessage = $"Error connecting to service: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri} when setting token", config.ServiceName, method.Method, uri);
            }
            catch (HttpRequestException ex)
            {
                wrapper.Success = false;
                wrapper.ErrorMessage = $"Error connecting to service: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
                wrapper.StatusCode = ex.StatusCode ?? HttpStatusCode.InternalServerError;
                wrapper.StatusReason = ex.Message;
            }
            catch (JsonException ex)
            {
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.InternalServerError;  // set 500
                wrapper.ErrorMessage = $"Error deserialising data: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
            }
            catch (Exception ex)
            {
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.InternalServerError;  // set 500
                wrapper.ErrorMessage = $"Error retrieving the data: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
            }

            return wrapper;
        }

        private async Task SetAuthorisationToken<T>(HttpRequestMessage request, IResponseWrapper<T> wrapper)
        {
            if (tokenService != null)
            {
                logger.LogDebug("{service} using token service {type} to get auth token", config.ServiceName, tokenService.GetType());

                var token = await tokenService.GetAuthToken(client);

                if (!token.IsValid)
                {
                    throw new InvalidTokenException($"The {typeof(ITokenService)} API token is invalid: " + token);
                }

                tokenService.AddTokenToHeader(request.Headers, token);
                wrapper.Token = token;
            }
        }

        private async Task SendRequest<T, E>(Uri uri, HttpRequestMessage request, ResponseWrapper<T, E> wrapper, bool includeJson, CancellationToken cancellationToken)
        {
            using (HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                await ProcessResponse(uri, wrapper, response, includeJson, cancellationToken: cancellationToken);
            }
        }

        /// <summary>
        /// Makes a DELETE JSON request with path parameters
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <param name="pathParameters">The path parameters</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Delete<T>(string path, bool includeJson = false, CancellationToken cancellationToken = default, params string[] pathParameters)
        {
            path = BuildUriPath(path, pathParameters);

            return await Request<T>(HttpMethod.Delete, path, null, includeJson, cancellationToken);
        }

        /// <summary>
        /// POSTs the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Post<T>(string path, object model, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);

            var uri = config.ApiBaseUri.Append(path);
            return await Post<T>(uri, model, includeJson, cancellationToken);
        }

        /// <summary>
        /// POSTs the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> Post<T, E>(string path, object model, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);

            var uri = config.ApiBaseUri.Append(path);
            return await Post<T, E>(uri, model, includeJson, cancellationToken);
        }

        /// <summary>
        /// POSTs the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="uri">The full URI</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Post<T>(Uri uri, object model, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await Send<T>(HttpMethod.Post, uri, model, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// POSTs the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="uri">The full URI</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> Post<T, E>(Uri uri, object model, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await Send<T, E>(HttpMethod.Post, uri, model, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// PUTs the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Put<T>(string path, object model, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            return await Put<T>(uri, model, includeJson, cancellationToken);
        }

        /// <summary>
        /// PUTs the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="uri">The full URI</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Put<T>(Uri uri, object model, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await Send<T>(HttpMethod.Put, uri, model, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// PATCHes the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="path">The URL path fragment</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Patch<T>(string path, object model, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            return await Patch<T>(uri, model, includeJson, cancellationToken);
        }

        /// <summary>
        /// PATCHes the given model (which is serialised to JSON) to the API endpoint
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="uri">The full URI</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Patch<T>(Uri uri, object model, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await Send<T>(HttpMethod.Patch, uri, model, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Sends the given model (which is serialised to JSON) to the API endpoint using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="method">The HTTP method eg. POST or PUT</param>
        /// <param name="path">The relative URL path fragment</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Send<T>(HttpMethod method, string path, object model, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            return await Send<T>(method, uri, model, includeJson, cancellationToken);
        }

        /// <summary>
        /// Sends the given model (which is serialised to JSON) to the API endpoint using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="method">The HTTP method eg. POST or PUT</param>
        /// <param name="path">The relative URL path fragment</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> Send<T, E>(HttpMethod method, string path, object model, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            return await Send<T, E>(method, uri, model, includeJson, cancellationToken);
        }

        /// <summary>
        /// Sends the given model (which is serialised to JSON) to the API endpoint using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="method">The HTTP method eg. POST or PUT</param>
        /// <param name="uri">The full URI</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Opitonal cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> Send<T>(HttpMethod method, Uri uri, object model, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentNullException.ThrowIfNull(uri);

            string json = JsonSerializer.Serialize(model, this.JsonSerializerOptions);

            return await SendJson<T>(method, uri, json, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Sends the given model (which is serialised to JSON) to the API endpoint using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The type to deserialise any error response to</typeparam>
        /// <param name="method">The HTTP method eg. POST or PUT</param>
        /// <param name="uri">The full URI</param>
        /// <param name="model">The model to serialise and post</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Opitonal cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> Send<T, E>(HttpMethod method, Uri uri, object model, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentNullException.ThrowIfNull(uri);

            string json = JsonSerializer.Serialize(model, this.JsonSerializerOptions);

            return await SendJson<T, E>(method, uri, json, includeJson: includeJson, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Sends the raw JSON to the relative endpoint using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <param name="method">The HTTP method eg. POST or PUT</param>
        /// <param name="path">The relative URL path fragment</param>
        /// <param name="json">The raw JSON string</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T>> SendJson<T>(HttpMethod method, string path, string json, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            return await SendJson<T>(method, uri, json, includeJson, cancellationToken);
        }

        /// <summary>
        /// Sends the raw JSON to the relative endpoint using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type to deserialise the response to</typeparam>
        /// <typeparam name="E">The error model to parse errors into</typeparam>
        /// <param name="method">The HTTP method eg. POST or PUT</param>
        /// <param name="path">The relative URL path fragment</param>
        /// <param name="json">The raw JSON string</param>
        /// <param name="queryParameters">Optional parameters</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response and the raw JSON</returns>
        public async Task<ResponseWrapper<T, E>> SendJson<T, E>(HttpMethod method, string path, string json, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            path = BuildUriQueryParameters(path, queryParameters);
            var uri = config.ApiBaseUri.Append(path);

            return await SendJson<T, E>(method, uri, json, includeJson, cancellationToken);
        }

        /// <summary>
        /// Sends a raw JSON string to a URL using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type you expect to return from the request</typeparam>
        /// <param name="method">The HTTP method</param>
        /// <param name="uri">The URL to send to</param>
        /// <param name="json">The JSON payload</param>
        /// <param name="includeJson">Whether to include the raw JSON in the response</param>
        /// <param name="cancellationToken">Opitonal cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        public async Task<ResponseWrapper<T>> SendJson<T>(HttpMethod method, Uri uri, string json, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            var result = await SendJson<T, ErrorResponse>(method, uri, json, includeJson, cancellationToken);

            return new ResponseWrapper<T>()
            {
                ErrorMessage = result.ErrorMessage,
                StatusCode = result.StatusCode,
                ErrorModel = result.ErrorModel,
                Json = result.Json,
                JsonRequested = result.JsonRequested,
                Model = result.Model,
                Payload = result.Payload,
                RequestUrl = result.RequestUrl,
                StatusReason = result.StatusReason,
                Success = result.Success,
                Token = result.Token,
            };
        }

        /// <summary>
        /// Sends a raw JSON string to a URL using the given <see cref="HttpMethod"/>
        /// </summary>
        /// <typeparam name="T">The type you expect to return from the request</typeparam>
        /// <typeparam name="E">The error model to parse errors into</typeparam>
        /// <param name="method">The HTTP method</param>
        /// <param name="uri">The URL to send to</param>
        /// <param name="json">The JSON payload</param>
        /// <param name="includeJson">Whether to include the raw JSON in the response</param>
        /// <param name="cancellationToken">Opitonal cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        public async Task<ResponseWrapper<T, E>> SendJson<T, E>(HttpMethod method, Uri uri, string json, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(json);
            ArgumentNullException.ThrowIfNull(uri);

            var content = new StringContent(json, Encoding.UTF8, MediaTypeNames.Application.Json);

            logger.LogDebug("{service} - The raw JSON Payload to {uri} using method {method} was\n{json}", config.ServiceName, method, uri, json);

            var wrapper = new ResponseWrapper<T, E>()
            {
                Payload = json,
                RequestUrl = uri
            };

            var request = new HttpRequestMessage(method, uri)
            {
                Content = content,
                VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher
            };

            try
            {
                await SetAuthorisationToken(request, wrapper);

                using (HttpResponseMessage response = await client.SendAsync(request, cancellationToken))
                {
                    await ProcessResponse(uri, wrapper, response, includeJson, cancellationToken: cancellationToken);
                }
            }
            // 1. Catch Cancellation/Timeout First
            catch (OperationCanceledException ex)
            {
                // Case A: The user cancelled (browser closed, nav away)
                if (cancellationToken.IsCancellationRequested)
                {
                    // Rethrow immediately. Do not log. Do not return a wrapper. This allows the Controller/Middleware to handle the disconnect cleanly.
                    throw;
                }

                // Case B: The HttpClient timed out (User is still waiting)
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.RequestTimeout;
                wrapper.ErrorMessage = $"The HTTP request to {uri} timed out.";
                logger.LogError(ex, "{service} API {method} {uri} timed out", config.ServiceName, method.Method, uri);
            }
            catch (InvalidTokenException ex)
            {
                wrapper.Success = false;
                wrapper.StatusCode = HttpStatusCode.Unauthorized;
                wrapper.ErrorMessage = $"Error connecting to service: {ex.Message}";
                logger.LogError(ex, "{service} API {method} exception {uri} when setting token", config.ServiceName, method.Method, uri);
            }
            catch (HttpRequestException ex)
            {
                wrapper.ErrorMessage = $"A connection related error occurred whilst sending your data. Please try again in a few minutes.";
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
                wrapper.StatusCode = ex.StatusCode ?? HttpStatusCode.InternalServerError;
                wrapper.StatusReason = ex.Message;
            }
            catch (JsonException ex)
            {
                wrapper.ErrorMessage = $"The HTTP request to {uri} encounted an error deserialising the model to {typeof(T)}";
                logger.LogError(ex, "{service} API {method} {uri} encountered an error deserialising the model to {type}", config.ServiceName, method.Method, uri, typeof(T));
            }
            catch (Exception ex)
            {
                wrapper.ErrorMessage = $"An error occurred whilst sending your data with {config.ServiceName}. Please try again later.";
                logger.LogError(ex, "{service} API {method} exception {uri}", config.ServiceName, method.Method, uri);
            }

            return wrapper;
        }

        /// <summary>
        /// POSTs a "raw" JSON string to the URI
        /// </summary>
        /// <typeparam name="T">The type you expect the reponse to return</typeparam>
        /// <param name="uri">The endpoint</param>
        /// <param name="json">The raw JSON string to send</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<ResponseWrapper<T>> PostJson<T>(Uri uri, string json, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await SendJson<T>(HttpMethod.Post, uri, json, includeJson: includeJson, cancellationToken);
        }

        /// <summary>
        /// POSTs a "raw" JSON string to the URI
        /// </summary>
        /// <typeparam name="T">The type you expect the reponse to return</typeparam>
        /// <typeparam name="E">The error model to parse errors into</typeparam>
        /// <param name="uri">The endpoint</param>
        /// <param name="json">The raw JSON string to send</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<ResponseWrapper<T, E>> PostJson<T, E>(Uri uri, string json, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await SendJson<T, E>(HttpMethod.Post, uri, json, includeJson: includeJson, cancellationToken);
        }

        /// <summary>
        /// POSTs a "raw" JSON string to the relative path
        /// </summary>
        /// <typeparam name="T">The type you expect the reponse to return</typeparam>
        /// <param name="path">The relative path</param>
        /// <param name="json">The raw JSON string to send</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        public async Task<ResponseWrapper<T>> PostJson<T>(string path, string json, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await SendJson<T>(HttpMethod.Post, path, json, queryParameters, includeJson, cancellationToken);
        }

        /// <summary>
        /// POSTs a "raw" JSON string to the relative path
        /// </summary>
        /// <typeparam name="T">The type you expect the reponse to return</typeparam>
        /// <param name="path">The relative path</param>
        /// <param name="json">The raw JSON string to send</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapper that contains the response</returns>
        public async Task<ResponseWrapper<T, E>> PostJson<T, E>(string path, string json, Dictionary<string, StringValues>? queryParameters = null, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await SendJson<T, E>(HttpMethod.Post, path, json, queryParameters, includeJson, cancellationToken);
        }

        /// <summary>
        /// Posts data using Form Encoded parameters (x-www-form-urlencoded) and returns a strongly-typed response
        /// </summary>
        /// <typeparam name="T">The type of your expected response object</typeparam>
        /// <param name="path">The relative path to post to</param>
        /// <param name="keyValues">The key values to send form encoded</param>
        /// <param name="includeJson">Sets whether to include the raw JSON in the response. The default is false as this has a slight overhead.</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        /// <returns>A wrapped response</returns>
        public async Task<ResponseWrapper<T>> PostFormEncoded<T>(string path, Dictionary<string, string>? keyValues, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            keyValues ??= [];
            var payload = new FormUrlEncodedContent(keyValues);
            var payloadString = await payload.ReadAsStringAsync(cancellationToken);
            var uri = config.ApiBaseUri.Append(path);

            var wrapper = new ResponseWrapper<T>()
            {
                Payload = payloadString,
                RequestUrl = uri
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = payload,
                VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher
            };

            await SetAuthorisationToken(request, wrapper);

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            await ProcessResponse(uri, wrapper, response, includeJson, cancellationToken: cancellationToken);
            return wrapper;
        }


        /// <summary>
        /// Processes the response from the API and populates the response in the <see cref="ResponseWrapper{T}"/>
        /// </summary>
        /// <typeparam name="T">The type of the response model</typeparam>
        /// <param name="uri">The URI of the request</param>
        /// <param name="wrapper">The wrapper that contains the response and associated data</param>
        /// <param name="response">The raw HTTP response message returned by the HTTP client</param>
        /// <param name="includeJson">Whether to include the raw JSON</param>
        /// <param name="serialiseOnError">Whether to serialise the error response to the model</param>
        /// <param name="cancellationToken">Optional cancellation token</param>
        public async Task ProcessResponse<T>(Uri uri, ResponseWrapper<T> wrapper, HttpResponseMessage response, bool includeJson, bool serialiseOnError = false, CancellationToken cancellationToken = default)
        {
            wrapper.StatusCode = response.StatusCode;
            wrapper.StatusReason = response.ReasonPhrase;
            wrapper.JsonRequested = includeJson;

            if (response.IsSuccessStatusCode)
            {
                await HandleSuccessResponse<T>(uri, wrapper, response, includeJson, cancellationToken: cancellationToken);
            }
            else
            {
                await HandleErrorResponse<T>(uri, wrapper, response, includeJson, serialiseOnError, cancellationToken: cancellationToken);
            }
        }

        public async Task ProcessResponse<T, E>(Uri uri, ResponseWrapper<T, E> wrapper, HttpResponseMessage response, bool includeJson, CancellationToken cancellationToken = default)
        {
            wrapper.StatusCode = response.StatusCode;
            wrapper.StatusReason = response.ReasonPhrase;
            wrapper.JsonRequested = includeJson;

            if (response.IsSuccessStatusCode)
            {
                await HandleSuccessResponse<T>(uri, wrapper, response, includeJson, cancellationToken: cancellationToken);
            }
            else
            {
                await HandleErrorResponse<T, E>(uri, wrapper, response, cancellationToken: cancellationToken);
            }
        }

        public async Task HandleSuccessResponse<T>(Uri uri, IResponseWrapper<T> wrapper, HttpResponseMessage response, bool includeJson, CancellationToken cancellationToken)
        {
            wrapper.Success = true;

            if (includeJson)
            {
                var json = await response.Content.ReadAsStringAsync(cancellationToken) ?? string.Empty;
                wrapper.Json = json;

                if (json?.Length > 2048)
                {
                    logger.LogDebug("{service} response from {uri}. JSON Length: {length}", config.ServiceName, uri, json.Length);
                }
                else
                {
                    logger.LogDebug("{service} response from {uri} request was:\n{json}", config.ServiceName, uri, json);
                }

                if (!string.IsNullOrEmpty(json))
                {
                    wrapper.Model = JsonSerializer.Deserialize<T>(json, this.JsonSerializerOptions);
                }
            }
            else
            {
                if (response.Content != null)
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.NoContent) // technically NoContent is a success code, but there's no content to deserialise
                    {
                        wrapper.Model = default;
                    }
                    else
                    {
                        wrapper.Model = await response.Content.ReadFromJsonAsync<T>(this.JsonSerializerOptions, cancellationToken);
                    }
                }
            }
        }

        public async Task HandleErrorResponse<T>(Uri uri, ResponseWrapper<T> wrapper, HttpResponseMessage response, bool includeJson, bool serialiseOnError, CancellationToken cancellationToken)
        {
            wrapper.Success = false;

            try
            {
                if ((includeJson || serialiseOnError) && response.Content != null)
                {
                    var json = await response.Content.ReadAsStringAsync(cancellationToken) ?? string.Empty;
                    wrapper.Json = json;

                    if (serialiseOnError && !string.IsNullOrEmpty(json))
                    {
                        try
                        {
                            wrapper.Model = JsonSerializer.Deserialize<T>(json, this.JsonSerializerOptions);
                        }
                        catch (OperationCanceledException)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                throw;
                            }
                        }
                        catch (JsonException ex)
                        {
                            logger.LogWarning(ex, "{service} API JSON deserialization issue for request {uri}.\n{json}", config.ServiceName, uri, wrapper.Json);
                        }
                    }
                }

                wrapper.ErrorModel = new ErrorResponse()
                {
                    Id = uri.ToString(),
                    Code = response.StatusCode.ToString(),
                    StatusCode = (int)response.StatusCode,
                    Message = $"{config.ServiceName} returned {response.StatusCode} {response.ReasonPhrase}"
                };

                wrapper.ErrorMessage = wrapper.ErrorModel.Message;

                logger.LogWarning("{service} API returned an error: {error} ({statusCode}: {statusReason}) for request {uri}.\n{json}",
                    config.ServiceName, wrapper.ErrorModel, wrapper.StatusCode, wrapper.StatusReason, uri, wrapper.Json);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "{service} API JSON deserialization issue for request {uri}.\n{json}", config.ServiceName, uri, wrapper.Json);
            }
        }
        public async Task HandleErrorResponse<T, E>(Uri uri, ResponseWrapper<T, E> wrapper, HttpResponseMessage response, CancellationToken cancellationToken)
        {
            wrapper.Success = false;

            try
            {
                if (response.Content != null)
                {
                    var json = await response.Content.ReadAsStringAsync(cancellationToken) ?? string.Empty;
                    wrapper.Json = json;

                    if (!string.IsNullOrEmpty(json))
                    {
                        try
                        {
                            wrapper.ErrorModel = JsonSerializer.Deserialize<E>(json, this.JsonSerializerOptions);
                        }
                        catch (OperationCanceledException)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                throw;
                            }
                        }
                        catch (JsonException ex)
                        {
                            logger.LogWarning(ex, "{service} API JSON deserialization issue for request {uri}.\n{json}", config.ServiceName, uri, wrapper.Json);
                        }
                    }
                }

                wrapper.ErrorMessage = wrapper.Json;

                logger.LogWarning("{service} API returned an error: {error} ({statusCode}: {statusReason}) for request {uri}.\n{json}",
                    config.ServiceName, wrapper.ErrorModel, wrapper.StatusCode, wrapper.StatusReason, uri, wrapper.Json);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "{service} API JSON deserialization issue for request {uri}.\n{json}", config.ServiceName, uri, wrapper.Json);
            }
        }

        public async Task ProcessRawResponse(Uri uri, ResponseWrapper<string> wrapper, HttpResponseMessage response, CancellationToken cancellationToken = default)
        {
            wrapper.StatusCode = response.StatusCode;
            wrapper.StatusReason = response.ReasonPhrase;
            wrapper.JsonRequested = true;

            if (response.IsSuccessStatusCode)
            {
                wrapper.Success = true;

                if (response.StatusCode == HttpStatusCode.NoContent || response.Content == null)
                {
                    wrapper.Json = string.Empty;
                    wrapper.Model = string.Empty;
                    return;
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken) ?? string.Empty;

                wrapper.Json = json;
                wrapper.Model = json;

                logger.LogDebug("{service} raw response from {uri}. Length: {length}", config.ServiceName, uri, json.Length);
            }
            else
            {
                await HandleErrorResponse(uri, wrapper, response, includeJson: true, serialiseOnError: false, cancellationToken);
            }
        }

        /// <summary>
        /// Builds up a URI by adding on query string parameters
        /// </summary>
        /// <param name="path">The base path</param>
        /// <param name="queryParameters">The query string parameters to add</param>
        /// <returns>The concatenated path</returns>
        public static string BuildUriQueryParameters(string path, Dictionary<string, StringValues>? queryParameters)
        {
            if (queryParameters == null || queryParameters.Count == 0)
            {
                return path;
            }

            return QueryHelpers.AddQueryString(path, queryParameters);
        }

        /// <summary>
        /// Builds up a URI based on the start path and any path segment parameters
        /// </summary>
        /// <param name="path">The base path</param>
        /// <param name="pathParameters">The path segments</param>
        /// <returns>The concatendated path</returns>
        public static string BuildUriPath(string path, params string[] pathParameters)
        {
            if (pathParameters == null || pathParameters.Length == 0)
            {
                return path;
            }

            var basePath = path.TrimEnd('/') + "/";

            var segments = pathParameters
                .Select(p => p?.Trim('/'))
                .Where(p => !string.IsNullOrEmpty(p))
                .Select(p => Uri.EscapeDataString(p!));

            return basePath + string.Join("/", segments);
        }

    }
}