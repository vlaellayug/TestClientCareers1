namespace Ph.JobAlerts.Models
{
    public class SubscribeRequest
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool Resubscribe { get; set; }
    }
}
