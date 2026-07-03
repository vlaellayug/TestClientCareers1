using Microsoft.Extensions.Logging;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Ph.Alumni.Services;

/// <summary>
/// Production <see cref="IAlumniTagService"/>. Looks up the singleton
/// <c>alumniTagFolder</c> node anywhere in the published content tree and
/// enumerates its <c>alumniTag</c> children. Joins on <c>hdAlumniTag</c>
/// via <see cref="IAlumniDataAccess"/>.
///
/// Singleton lifetime is safe because both <see cref="IUmbracoContextFactory"/>
/// and <see cref="IAlumniDataAccess"/> create their own per-call scopes.
/// </summary>
public sealed class AlumniTagService : IAlumniTagService
{
    private const string TagFolderDocTypeAlias = "alumniTagFolder";
    private const string TagDocTypeAlias = "alumniTag";

    private readonly IUmbracoContextFactory contextFactory;
    private readonly IAlumniDataAccess dal;
    private readonly ILogger<AlumniTagService> logger;

    public AlumniTagService(
        IUmbracoContextFactory contextFactory,
        IAlumniDataAccess dal,
        ILogger<AlumniTagService> logger)
    {
        this.contextFactory = contextFactory;
        this.dal = dal;
        this.logger = logger;
    }

    public Task<IReadOnlyList<AlumniTagDto>> ListAvailableAsync(string? culture = null, CancellationToken ct = default)
    {
        var tags = LoadTagsByKey(culture).Values
            .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return Task.FromResult<IReadOnlyList<AlumniTagDto>>(tags);
    }

    public async Task<IReadOnlyList<AlumniTagDto>> GetForAlumniAsync(int alumniId, string? culture = null, CancellationToken ct = default)
    {
        var assignedKeys = await dal.GetTagKeysAsync(alumniId, ct);
        if (assignedKeys.Count == 0)
        {
            return Array.Empty<AlumniTagDto>();
        }

        var byKey = LoadTagsByKey(culture);
        return assignedKeys
            .Where(k => byKey.ContainsKey(k))
            .Select(k => byKey[k])
            .ToList();
    }

    public async Task SetTagsAsync(int alumniId, IEnumerable<Guid> tagKeys, CancellationToken ct = default)
    {
        var known = LoadTagsByKey(culture: null);
        var validated = tagKeys
            .Where(k => k != Guid.Empty && known.ContainsKey(k))
            .Distinct()
            .ToList();

        await dal.ReplaceTagsAsync(alumniId, validated, ct);
    }

    /// <summary>
    /// One-shot read of the published tag set, keyed by node key. Returns an
    /// empty dictionary if the tags folder hasn't been created yet (fresh
    /// install / content not authored) — callers degrade gracefully.
    /// </summary>
    private Dictionary<Guid, AlumniTagDto> LoadTagsByKey(string? culture)
    {
        try
        {
            using var ctxRef = contextFactory.EnsureUmbracoContext();
            var folder = ctxRef.UmbracoContext.Content?
                .GetAtRoot()
                .SelectMany(root => root.DescendantsOrSelf())
                .FirstOrDefault(n => n.ContentType.Alias.Equals(TagFolderDocTypeAlias, StringComparison.OrdinalIgnoreCase));

            if (folder is null)
            {
                return new Dictionary<Guid, AlumniTagDto>();
            }

            return folder.Children?
                .Where(c => c.ContentType.Alias.Equals(TagDocTypeAlias, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(
                    c => c.Key,
                    c => new AlumniTagDto
                    {
                        Key = c.Key,
                        Name = c.Name(culture) ?? c.Name ?? string.Empty,
                    })
                ?? new Dictionary<Guid, AlumniTagDto>();
        }
        catch (OperationCanceledException)
        {
            // Don't swallow cancellation as a content-resolution failure.
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[AlumniTag] Could not resolve tag folder; returning empty set.");
            return new Dictionary<Guid, AlumniTagDto>();
        }
    }
}
