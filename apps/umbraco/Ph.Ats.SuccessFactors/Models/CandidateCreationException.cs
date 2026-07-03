namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Custom exception thrown when there is an issue creating a candidate
    /// </summary>
    public class CandidateCreationException : Exception
    {
        public int? UpstreamStatusCode { get; }

        public CandidateCreationException(string message, int? upstreamStatusCode = null)
            : base(message)
        {
            UpstreamStatusCode = upstreamStatusCode;
        }
    }
}
