namespace Ph.Rest
{
    /// <summary>
    /// Represents a standard error response model
    /// </summary>
    public interface IErrorResponse
    {
        /// <summary>
        /// Gets any error code
        /// </summary>
        string Code { get; set; }

        /// <summary>
        /// Gets any identifier for the request that caused this
        /// </summary>
        string Id { get; set; }

        /// <summary>
        /// Gets any error message
        /// </summary>
        string Message { get; set; }

        /// <summary>
        /// Gets the HTTP status code
        /// </summary>
        int StatusCode { get; set; }
    }
}