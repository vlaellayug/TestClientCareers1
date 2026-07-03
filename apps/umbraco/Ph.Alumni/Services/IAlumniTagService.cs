using Ph.Alumni.Models;

namespace Ph.Alumni.Services;

/// <summary>
/// Reads the alumni tag taxonomy (published <c>alumniTag</c> content nodes
/// under the <c>Alumni Tags</c> folder in Site Settings) and manages the
/// <c>hdAlumniTag</c> join. Tag identity is the Umbraco content key (Guid).
///
/// Set-replacement semantics: <see cref="SetTagsAsync"/> wipes the alumni's
/// current rows and inserts the supplied set. Any submitted keys that don't
/// match a published tag node are silently filtered out so callers can't
/// pollute the join with stale references.
/// </summary>
public interface IAlumniTagService
{
    /// <summary>
    /// All published tags in tree order. Names resolved in the supplied
    /// culture (defaults to the current request culture if null).
    /// </summary>
    Task<IReadOnlyList<AlumniTagDto>> ListAvailableAsync(string? culture = null, CancellationToken ct = default);

    /// <summary>
    /// Tags currently attached to an alumni. Orphaned join rows (target node
    /// deleted or unpublished) are filtered out.
    /// </summary>
    Task<IReadOnlyList<AlumniTagDto>> GetForAlumniAsync(int alumniId, string? culture = null, CancellationToken ct = default);

    /// <summary>
    /// Replaces the alumni's tag set with the supplied keys. Unknown / deleted
    /// keys are dropped before persistence. De-duplicates input.
    /// </summary>
    Task SetTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default);
}
