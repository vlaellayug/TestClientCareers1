namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Snapshot of the durable queue's state for today's bucket. Surfaced on the back-office dashboard so
    /// operators can spot stuck rows, dead-lettered subscriptions, and unflushed retries without running SQL.
    /// </summary>
    public sealed class QueueHealth
    {
        /// <summary>The bucket date these counts apply to (today's UTC date).</summary>
        public DateTime BucketDate { get; set; }

        /// <summary>Rows waiting to be sent (or scheduled to retry).</summary>
        public int Pending { get; set; }

        /// <summary>Rows currently claimed by a worker. Non-zero here for more than ~2× <c>PollingInterval</c> is a stuck worker.</summary>
        public int InFlight { get; set; }

        /// <summary>Rows sent successfully today.</summary>
        public int Sent { get; set; }

        /// <summary>Rows that hit a terminal failure (intermediate "Failed" state, not <see cref="Dead"/>).</summary>
        public int Failed { get; set; }

        /// <summary>Rows that exhausted retries or hit a permanent failure. Inspect <c>LastError</c> to triage.</summary>
        public int Dead { get; set; }

        /// <summary>Total rows across all statuses for today's bucket.</summary>
        public int Total { get; set; }
    }
}
