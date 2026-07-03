namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// A response back from sending alerts
    /// </summary>
    public sealed class SendAlertsResponse
    {
        /// <summary>
        /// Date/time the run started
        /// </summary>
        public DateTime DateStarted { get; set; } = DateTime.Now;

        /// <summary>
        /// Date/time the run completed
        /// </summary>
        public DateTime DateFinished { get; set; } = DateTime.Now;

        /// <summary>
        /// The number of emails succesfully sent
        /// </summary>
        public int EmailsSent { get; set; }

        /// <summary>
        /// The number of emails that failed to send
        /// </summary>
        public int FailedEmails { get; set; }

        /// <summary>
        /// Get whether the operation completed
        /// </summary>
        public bool Completed { get; set; }

        /// Gets how many inactive subscriptions were removed
        /// </summary>
        public int InactiveRemoved { get; set; }

        /// Gets how many expired subscriptions were deleted
        /// </summary>
        public int ExpiredDeleted { get; set; }

        /// <summary>
        /// Gets how long the operation took
        /// </summary>
        public TimeSpan TimeToComplete { get; set; } = TimeSpan.Zero;

        /// <summary>
        /// Get a message about the operation
        /// </summary>
        public string Message => $"Completed: {Completed}. Sent {EmailsSent} emails successfully. There were {FailedEmails} that failed to send. Maintenance removed {InactiveRemoved} inactive subscriptions and deleted {ExpiredDeleted} expired subscriptions. The operation took {TimeToComplete}.";

        public override string ToString() => this.Message;
    }
}
