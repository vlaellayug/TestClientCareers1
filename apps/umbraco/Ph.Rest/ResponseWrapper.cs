using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Ph.Rest
{
    public interface IResponseWrapper<T>
    {
        bool Success { get; set; }

        string? Json { get; set; }

        T? Model { get; set; }

        public IAccessToken? Token { get; set; }
    }

    /// <summary>
    /// Wrapper that encapsulates a JSON response
    /// </summary>
    /// <typeparam name="T">The type of object to be converted to</typeparam>
    public class ResponseWrapper<T, E> : IResponseWrapper<T>
    {
        /// <summary>
        /// Gets the JSON payload sent
        /// </summary>
        public string? Payload { get; internal set; }

        /// <summary>
        /// Get the raw JSON returned from the API
        /// </summary>
        public string? Json { get; set; } = string.Empty;

        /// <summary>
        /// Gets whether the raw JSON was requested. If so check <see cref="Json"/> property.
        /// </summary>
        public bool JsonRequested { get; set; }

        /// <summary>
        /// Gets the authorisation token used in the request
        /// </summary>
        public IAccessToken? Token { get; set; }

        /// <summary>
        /// Gets the URL used for the request
        /// </summary>
        public Uri? RequestUrl { get; set; }

        /// <summary>
        /// Get or set the deserialised response object
        /// </summary>
        public T? Model { get; set; }

        /// <summary>
        /// Gets whether a <see cref="Model"/> has been set
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Model))]
        public bool HasModel => this.Model != null;

        [MemberNotNullWhen(returnValue: true, nameof(Model))]
        /// <summary>
        /// Get whether the response is a success
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets any API error
        /// </summary>
        public E? ErrorModel { get; set; }

        /// <summary>
        /// Gets whether there is an <see cref="ErrorModel"/> returned
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(ErrorModel))]
        public bool HasErrorModel => this.ErrorModel != null;

        /// <summary>
        /// Get any "friendly" error message if response not success
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets the HTTP Status Code returned
        /// </summary>
        public HttpStatusCode StatusCode { get; set; }

        /// <summary>
        /// Gets the HTTP status reason phrase for the <see cref="StatusCode"/>
        /// </summary>
        public string? StatusReason { get; set; }

        public override string ToString()
        {
            return $"URL: {RequestUrl}, Success: {Success}, Code: {StatusCode}, Model: {typeof(T)}, Error: {ErrorMessage}, ErrorResponse: {ErrorModel}";
        }
    }

    /// <summary>
    /// Wrapper that encapsulates a JSON response
    /// </summary>
    /// <typeparam name="T">The type of object to be converted to</typeparam>
    public sealed class ResponseWrapper<T> : ResponseWrapper<T, IErrorResponse>, IResponseWrapper<T>
    {
        // Inherits all members from ResponseWrapper<T, IErrorResponse>
    }
}