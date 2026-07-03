namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Custom exception thrown when a candidate already has an application for the requested job requisition.
    /// </summary>
    public class AlreadyAppliedException : Exception
    {
        public AlreadyAppliedException(string message, ExistingApplicationCheckResult existingApplication)
            : base(message)
        {
            ExistingApplication = existingApplication;
        }

        public ExistingApplicationCheckResult ExistingApplication { get; }
    }
}
