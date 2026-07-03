using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Ph.Ats.WorkdayDirect.Soap.Models
{
    /// <summary>
    /// Represents the response from a SOAP request to Workday.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class SoapResponse<T> where T : class
    {
        /// <summary>
        /// Gets or sets the path to the XML template used for the request.
        /// </summary>
        public required string XmlTemplatePath { get; set; }

        /// <summary>
        /// Gets or sets the endpoint URI for the SOAP request.
        /// </summary>
        public required Uri Endpoint { get; set; }

        /// <summary>
        /// Gets or sets the data converted to a typed model from the SOAP request. This can be null if the request failed or if the response was not in the expected format.
        /// </summary>
        public T? Data { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the response contains data. This is true if the Data property is not null.
        /// </summary>
        [MemberNotNullWhen(true, nameof(Data))]
        public bool HasData { get; set; }

        /// <summary>
        /// Gets or sets the raw XML request sent to the SOAP endpoint. This can be useful for debugging purposes.
        /// </summary>
        public string? XmlRequest { get; set; }

        /// <summary>
        /// Gets or sets the raw XML response received from the SOAP endpoint. This can be useful for debugging purposes.
        /// </summary>
        public string? XmlResponse { get; set; } 

        /// <summary>
        /// Gets or sets the HTTP status code returned from the SOAP request.
        /// </summary>
        public HttpStatusCode StatusCode { get; set; }

        /// <summary>
        /// Gets a value indicating whether the request was successful (ie. has data and a 200 status code).
        /// </summary>
        [MemberNotNullWhen(true, nameof(Data))]
        public bool Success => StatusCode == HttpStatusCode.OK && this.Data != null;

        /// <summary>
        /// Gets or sets the error information if the request failed. This can be null if there was no error.
        /// </summary>
        [MemberNotNullWhen(false, nameof(Data))]
        public SoapError? Error { get; set; }

        /// <summary>
        /// Gets a value indicating whether there was an error in the request. This is true if the Error property is not null.
        /// </summary>
        public bool HasError => this.Error != null;
    }
}
