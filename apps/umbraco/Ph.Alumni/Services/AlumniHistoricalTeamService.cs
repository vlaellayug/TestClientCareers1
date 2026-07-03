using Microsoft.Extensions.Logging;
using Ph.Alumni.Data;
using Ph.Alumni.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Ph.Alumni.Services;

/// <summary>
/// Production <see cref="IAlumniHistoricalTeamService"/>. Resolves
/// <c>team</c> content nodes via <see cref="IUmbracoContextFactory"/> and
/// joins on <c>hdAlumniHistoricalTeam</c> via the DAL. Validates submitted
/// team keys against the published-content set so admins can't attach
/// arbitrary or stale references. The <c>team</c> doc type is the existing
/// site team page; Ph.Alumni does not own it.
/// </summary>
public sealed class AlumniHistoricalTeamService : IAlumniHistoricalTeamService
{
    private const string TeamDocTypeAlias = "team";
    private const string MastImagePropertyAlias = "mastImage";

    private readonly IUmbracoContextFactory contextFactory;
    private readonly IPublishedUrlProvider urlProvider;
    private readonly IAlumniDataAccess dal;
    private readonly ILogger<AlumniHistoricalTeamService> logger;

    public AlumniHistoricalTeamService(
        IUmbracoContextFactory contextFactory,
        IPublishedUrlProvider urlProvider,
        IAlumniDataAccess dal,
        ILogger<AlumniHistoricalTeamService> logger)
    {
        this.contextFactory = contextFactory;
        this.urlProvider = urlProvider;
        this.dal = dal;
        this.logger = logger;
    }

    public Task<IReadOnlyList<AlumniHistoricalTeamSummaryDto>> ListAvailableAsync(string? culture = null, CancellationToken ct = default)
    {
        var teams = LoadTeamsByKey(culture).Values
            .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return Task.FromResult<IReadOnlyList<AlumniHistoricalTeamSummaryDto>>(teams);
    }

    public async Task<IReadOnlyList<AlumniHistoricalTeamSummaryDto>> GetForAlumniAsync(int alumniId, string? culture = null, CancellationToken ct = default)
    {
        var assigned = await dal.GetHistoricalTeamKeysAsync(alumniId, ct);
        if (assigned.Count == 0)
        {
            return Array.Empty<AlumniHistoricalTeamSummaryDto>();
        }

        var byKey = LoadTeamsByKey(culture);
        return assigned
            .Where(k => byKey.ContainsKey(k))
            .Select(k => byKey[k])
            .ToList();
    }

    public async Task SetHistoricalTeamsAsync(int alumniId, IEnumerable<Guid> teamKeys, CancellationToken ct = default)
    {
        var known = LoadTeamsByKey(culture: null);
        var validated = teamKeys
            .Where(k => k != Guid.Empty && known.ContainsKey(k))
            .Distinct()
            .ToList();

        await dal.ReplaceHistoricalTeamsAsync(alumniId, validated, ct);
    }

    /// <summary>
    /// One-shot read of every published <c>team</c> node, keyed by node
    /// key. Returns an empty dictionary if no teams have been authored yet
    /// so callers degrade gracefully.
    /// </summary>
    private Dictionary<Guid, AlumniHistoricalTeamSummaryDto> LoadTeamsByKey(string? culture)
    {
        try
        {
            using var ctxRef = contextFactory.EnsureUmbracoContext();
            var teams = ctxRef.UmbracoContext.Content?
                .GetAtRoot()
                .SelectMany(root => root.DescendantsOrSelf())
                .Where(n => n.ContentType.Alias.Equals(TeamDocTypeAlias, StringComparison.OrdinalIgnoreCase));

            if (teams is null)
            {
                return new Dictionary<Guid, AlumniHistoricalTeamSummaryDto>();
            }

            return teams.ToDictionary(
                node => node.Key,
                node => new AlumniHistoricalTeamSummaryDto
                {
                    Key = node.Key,
                    Name = node.Name(culture) ?? node.Name ?? string.Empty,
                    Url = ResolveUrl(node, culture),
                    MastImageUrl = ResolveMastImageUrl(node, culture),
                });
        }
        catch (OperationCanceledException)
        {
            // Don't swallow cancellation as a content-resolution failure.
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[AlumniHistoricalTeam] Could not resolve historical-team set; returning empty.");
            return new Dictionary<Guid, AlumniHistoricalTeamSummaryDto>();
        }
    }

    private string? ResolveUrl(IPublishedContent node, string? culture)
    {
        try
        {
            return urlProvider.GetUrl(node, UrlMode.Default, culture);
        }
        catch
        {
            return null;
        }
    }

    private static string? ResolveMastImageUrl(IPublishedContent node, string? culture)
    {
        // mastBanner composition exposes mastImage (single MediaWithCrops).
        // Falls back to null if the editor hasn't authored one — the
        // front-end can render a placeholder.
        var media = node.Value<MediaWithCrops>(MastImagePropertyAlias, culture: culture, fallback: Fallback.ToLanguage);
        return media?.Url();
    }
}
