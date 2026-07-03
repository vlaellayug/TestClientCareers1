namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Represents an error that occurs during Workday authentication.
    /// </summary>
    public sealed class WorkdayAuthException : Exception
    {
        public WorkdayAuthException() { }

        public WorkdayAuthException(string message) : base(message) { }

        public WorkdayAuthException(string message, Exception innerException) : base(message, innerException) { }
    }
}
