namespace Ph.JobAlerts.Models
{
    public class JobAlert : IJobAlert
    {
        public Guid SubscriptionId { get; set; }

        public required string EmailTo { get; set; }

        public IEnumerable<SimpleJob> Jobs { get; set; } = Enumerable.Empty<SimpleJob>();

        public string Culture { get; set; } = string.Empty;

        public required DateTime CreateDate { get; set; }

        public override string ToString()
        {
            return $"{EmailTo} : {Culture}";
        }
    }
}
