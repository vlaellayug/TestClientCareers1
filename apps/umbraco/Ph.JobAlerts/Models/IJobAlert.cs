namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents a job alert entity
    /// </summary>
    public interface IJobAlert
    {
        /// <summary>
        /// Gets the unique subscription identifier
        /// </summary>
        Guid SubscriptionId { get; }

        /// <summary>
        /// Gets the culture for which the subscription was made
        /// </summary>
        string Culture { get; set; }

        /// <summary>
        /// Gets the email address alerts should be sent to
        /// </summary>
        string EmailTo { get; }

        /// <summary>
        /// Gets the date this subscription was first created
        /// </summary>
        DateTime CreateDate { get; }

        /// <summary>
        /// Gets the jobs that are part of this alert
        /// </summary>
        IEnumerable<SimpleJob> Jobs { get; }

        string ToString();
    }
}