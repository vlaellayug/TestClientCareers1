using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;

namespace Ph.Ats.WorkdayDirect.Rest
{
    /// <summary>
    /// Represents the response from a REST request to Workday.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public sealed class RestResponse<T> where T : class
    {
        /// <summary>
        /// Gets or sets the endpoint URI for the REST request.
        /// </summary>
        public required Uri Endpoint { get; set; }

        /// <summary>
        /// Gets or sets the data converted to a typed model from the REST request. This can be null if the request failed or if the response was not in the expected format.
        /// </summary>
        public T? Data { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the response contains data. This is true if the Data property is not null.
        /// </summary>
        [MemberNotNullWhen(true, nameof(Data))]
        public bool HasData { get; set; }

        /// <summary>
        /// Gets or sets the HTTP status code returned from the REST request.
        /// </summary>
        public HttpStatusCode StatusCode { get; set; }

        /// <summary>
        /// Gets whether the status code indicates success (2xx).
        /// </summary>
        public bool IsSuccessStatusCode { get; set; }    

        /// <summary>
        /// Gets a value indicating whether the request was successful (ie. has data and a success code).
        /// </summary>
        [MemberNotNullWhen(true, nameof(Data))]
        public bool Success => IsSuccessStatusCode && this.Data != null;

        /// <summary>
        /// Gets or sets the error information if the request failed. This could be JSON. This can be null if there was no error.
        /// </summary>
        [MemberNotNullWhen(false, nameof(Data))]
        public string? Error { get; set; }

        /// <summary>
        /// Gets or sets the error information if the request failed. This could be JSON. This can be null if there was no error.
        /// </summary>
        [MemberNotNullWhen(false, nameof(Data))]
        public string? ErrorContent { get; set; }

        /// <summary>
        /// Gets a value indicating whether there was an error in the request. This is true if the Error property is not null.
        /// </summary>
        public bool HasError => this.Error != null;

        /// <summary>
        /// Attempts to deserialize the ErrorContent into a strongly-typed error object.
        /// </summary>
        /// <typeparam name="TError">The type to deserialize the error content into.</typeparam>
        /// <param name="jsonOptions">The serialisation options</param>
        /// <returns>A deserialized error object, or null if ErrorContent is empty or deserialization fails.</returns>
        public TError? DeserializeError<TError>(JsonSerializerOptions jsonOptions) where TError : class
        {
            if (string.IsNullOrWhiteSpace(ErrorContent))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<TError>(ErrorContent, jsonOptions);
            }
            catch (JsonException)
            {
                // The error content was not valid JSON for the target type.
                // You could log this exception if needed.
                return null;
            }
        }
    }
}
