namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Gets the response from the <see cref="Services.IContentSecurityPolicyService"/>
    /// </summary>
    public sealed class CspResponse
    {
        /// <summary>
        /// Gets whether the CSP is enabled or not
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets whether the CSP header is report only (or not)
        /// </summary>
        public bool ReportOnly { get; set; }

        /// <summary>
        /// Gets the cryptographic nonce for this request
        /// </summary>
        public string? Nonce { get; set; }

        /// <summary>
        /// Gets the actual CSP policy string
        /// </summary>
        public string? Policy { get; set; }

        /// <summary>
        /// Gets the header value used to add the CSP
        /// </summary>
        public string Header => this.ReportOnly ? "Content-Security-Policy-Report-Only" : "Content-Security-Policy";

        public override string ToString() => $"{this.Header}: {this.Policy}";
    }
}
