namespace Ph.Ats.Workday.Services
{
    /// <summary>
    /// Legacy alias for the Workday report client abstraction.
    /// </summary>
    [Obsolete("Use IWorkdayReportClient instead.")]
    public interface IDataFormatService
        : IWorkdayReportClient
    {
    }
}
