namespace Ph.CultureHq.Services
{
    /// <summary>
    /// A typed outcome of an Approved Stories API call, mapped from the HTTP status and
    /// error code so callers can branch without inspecting raw status codes.
    /// </summary>
    public enum CultureHqOutcome
    {
        /// <summary>The request succeeded.</summary>
        Ok,

        /// <summary>The query string was rejected (HTTP 400 <c>invalid_query</c>).</summary>
        InvalidQuery,

        /// <summary>The organisation is not authorised for this partner (HTTP 400 <c>invalid_organization</c>).</summary>
        InvalidOrganization,

        /// <summary>The token was missing, invalid, inactive, or the partner is inactive (HTTP 401).</summary>
        Unauthorized,

        /// <summary>The partner rate limit was exceeded (HTTP 429 <c>rate_limited</c>).</summary>
        RateLimited,

        /// <summary>The API returned an unexpected server error (HTTP 5xx).</summary>
        ServerError,

        /// <summary>The request could not be completed (timeout, connection failure, or deserialisation error).</summary>
        TransportError
    }
}
