namespace Ph.Alumni.Data;

/// <summary>
/// Filter passed to <see cref="IAlumniDataAccess.SearchDirectoryAsync"/>.
/// Semantics:
/// <list type="bullet">
///   <item><description><c>Search</c> — case-insensitive substring on
///   <c>FirstName + ' ' + LastName</c> and <c>LastPosition</c>.
///   Null/empty = no text filter.</description></item>
///   <item><description><c>TagKeys</c> — "any of" match (alumni who have at
///   least one of the supplied tags). Empty / null = no tag filter.</description></item>
///   <item><description><c>TeamKey</c> — single historical team. Null = no
///   team filter.</description></item>
/// </list>
/// The query always restricts to <c>Status = Active</c>, regardless of filter.
/// </summary>
public sealed record AlumniDirectoryFilter(string? Search, Guid[]? TagKeys, Guid? TeamKey);

/// <summary>
/// One page of results plus the enclosing page metadata. Same envelope
/// shape used by the back-office list endpoints so the front-end can drive
/// a standard pager.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, long Total, int PageIndex, int PageSize);
