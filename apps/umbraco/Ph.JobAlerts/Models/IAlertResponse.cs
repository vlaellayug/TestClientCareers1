namespace Ph.JobAlerts.Models
{
    public interface IAlertResponse
    {
        string Message { get; }

        bool Success { get; }
    }
}