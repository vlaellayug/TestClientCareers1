using Ph.Alumni.Data;
using Ph.Alumni.Models;

namespace Ph.Alumni.Services;

/// <summary>
/// Cross-cutting alumni-directory search. Filter by free-text, tag set,
/// and / or historical team. Returns lightweight member summaries — the
/// directory is browsable by any active alumni, so it deliberately doesn't
/// expose email or richer profile fields.
/// </summary>
public interface IAlumniDirectoryService
{
    Task<PagedResult<AlumniMemberSummaryDto>> SearchAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default);
}
