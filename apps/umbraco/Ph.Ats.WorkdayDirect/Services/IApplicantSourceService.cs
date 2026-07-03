using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services
{
    public interface IApplicantSourceService
    {
        Task<SourceReference?> GetApplicantSourceOrDefault(string? incomingSource, string? languageCode = null, CancellationToken cancellationToken = default);
    }
}