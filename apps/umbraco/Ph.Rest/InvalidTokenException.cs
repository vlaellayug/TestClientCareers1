namespace Ph.Rest
{
    /// <summary>
    /// Exception thrown when an auth or access token is not valid
    /// </summary>
    public class InvalidTokenException : Exception
    {
        public InvalidTokenException()
        {
        }

        /// <summary>
        /// Creates a new exception when the auth or access token is invalid
        /// </summary>
        /// <param name="message">The error message</param>
        public InvalidTokenException(string message) : base(message)
        {
        }

        /// <summary>
        /// Creates a new exception when the auth or access token is invalid
        /// </summary>
        /// <param name="message">The error message</param>
        /// <param name="inner">Any inner exception</param>
        public InvalidTokenException(string message, Exception inner) : base(message, inner)
        {
        }
    }
}
