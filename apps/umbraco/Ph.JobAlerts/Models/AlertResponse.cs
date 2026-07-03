namespace Ph.JobAlerts.Models
{
    public sealed class AlertResponse : IAlertResponse
    {
        public AlertResponse(bool success, string message = "")
        {
            this.Success = success;
            this.Message = message;
        }

        public bool Success { get; private set; }

        public string Message { get; private set; }
    }
}
