namespace Ph.Alumni.Models;

public sealed class AlumniListPageDto
{
    public IReadOnlyList<AlumniListItemDto> Items { get; set; } = Array.Empty<AlumniListItemDto>();
    public long TotalItems { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public long QueryMs { get; set; }
}
