namespace Ph.Ats.WorkdayDirect.Soap.Models
{
    /// <summary>
    /// Gets error information from a SOAP request to Workday.
    /// </summary>
    public class SoapError
    {
        /// <summary>
        /// Gets the error fault code.
        /// </summary>
        public required string Code { get; set; }

        /// <summary>
        /// Gets the error fault message
        /// </summary>
        public required string Fault { get; set; }

        /// <summary>
        /// Gets the detailed error message.
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets any extended details about the error
        /// </summary>
        public string? Detail { get; set; }

        /// <summary>
        /// Gets the XPath expression that points to the error in the XML response (if applicable).
        /// </summary>
        public string? XPath { get; set; }

        /// <summary>
        /// Gets parsed validation messages when the SOAP fault contains one or more validation errors.
        /// </summary>
        public IReadOnlyList<string> ValidationMessages { get; set; } = [];

        public string? RawContent { get; set; } // To store the full error response content

        public override string ToString() => $"{Code}: {Fault} {Message} {Detail}".Trim();
    }
}
