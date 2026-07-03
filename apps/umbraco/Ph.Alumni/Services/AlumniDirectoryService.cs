using Ph.Alumni.Data;
using Ph.Alumni.Models;

namespace Ph.Alumni.Services;

/// <summary>
/// Thin mapper over <see cref="IAlumniDataAccess.SearchDirectoryAsync"/>.
/// The DAL already restricts to <c>Status = Active</c>, so this service is
/// just a record-to-DTO translation plus a cap on page size to prevent
/// callers from requesting a hundred thousand rows in one go.
/// </summary>
public sealed class AlumniDirectoryService : IAlumniDirectoryService
{
    private const int MaxPageSize = 100;

    private readonly IAlumniDataAccess dal;

    public AlumniDirectoryService(IAlumniDataAccess dal)
    {
        this.dal = dal;
    }

    public async Task<PagedResult<AlumniMemberSummaryDto>> SearchAsync(AlumniDirectoryFilter filter, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        if (pageIndex < 0) pageIndex = 0;
        if (pageSize <= 0) pageSize = 20;
        if (pageSize > MaxPageSize) pageSize = MaxPageSize;

        var page = await dal.SearchDirectoryAsync(filter, pageIndex, pageSize, ct);

        var items = page.Items
            .Select(r => new AlumniMemberSummaryDto
            {
                AlumniKey = r.Key,
                FirstName = r.FirstName ?? string.Empty,
                LastName = r.LastName ?? string.Empty,
                LastPosition = r.LastPosition,
            })
            .ToList();

        return new PagedResult<AlumniMemberSummaryDto>(items, page.Total, page.PageIndex, page.PageSize);
    }
}
