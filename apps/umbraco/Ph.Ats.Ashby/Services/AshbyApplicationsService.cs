using Microsoft.Extensions.Logging;
using Ph.Ats.Ashby.HttpRest;
using Ph.Ats.Ashby.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Provides the Ashby implementation of <see cref="IApplicationsService"/> for the
    /// Vacancies dashboard. Backed by Ashby's <c>application.list</c> and <c>application.info</c> endpoints.
    /// </summary>
    /// <remarks>
    /// <para>
    /// See https://developers.ashbyhq.com/reference/applicationlist and
    /// https://developers.ashbyhq.com/reference/applicationinfo.
    /// </para>
    /// <para>
    /// When an <c>applicationId</c> is supplied we hit <c>application.info</c> directly.
    /// </para>
    /// <para>
    /// For the general list we cannot simply take the first page of <c>application.list</c>: Ashby
    /// returns results in <c>createdAt</c> <b>ascending</b> order (oldest first) and provides no
    /// server-side sort control. Walking every page on a large tenant is too slow for a dashboard,
    /// so we use a sliding window via <c>createdAfter</c> and only paginate within that window.
    /// We then sort client-side by <c>createdAt</c> desc and take the top <paramref name="max"/>.
    /// If the window yields fewer than the requested <paramref name="max"/>, the window is
    /// widened in steps so a quiet tenant still returns useful data.
    /// </para>
    /// </remarks>
    public sealed class AshbyApplicationsService : IApplicationsService
    {
        // Ashby caps application.list at 100 results per page.
        private const int MaxPageSize = 100;

        // Sliding windows (in days), tried in order until we have at least max results or run out.
        // Start tight so the common "show me the latest applications" case returns in one fast page;
        // widen progressively for quieter tenants.
        private static readonly int[] CreatedAfterWindowsDays = [7, 14, 30, 60];

        // Hard cap on pages walked within a single window — guards against runaway pagination
        // if a window covers a very busy period.
        private const int MaxPagesPerWindow = 20;

        private readonly AshbyRestClient restClient;
        private readonly ILogger<AshbyApplicationsService> logger;

        public AshbyApplicationsService(AshbyRestClient restClient, ILogger<AshbyApplicationsService> logger)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.logger = logger;
        }

        public bool SupportsApplicationsList => true;

        public async Task<DataResponse<JobApplication>> GetDashboardApplications(int max, string? applicationId, string? jobId, CancellationToken ct = default)
        {
            var response = new DataResponse<JobApplication> { Data = [] };

            if (max <= 0)
            {
                return response;
            }

            // Direct lookup when an applicationId is supplied — application.list has no id filter
            // and the submit endpoint returns an unhyphenated UUID that the list response won't
            // match by string comparison. application.info handles both forms.
            if (!string.IsNullOrWhiteSpace(applicationId))
            {
                return await GetSingleByApplicationId(applicationId, ct);
            }

            List<AshbyApplicationListItem>? collected = null;

            foreach (var windowDays in CreatedAfterWindowsDays)
            {
                ct.ThrowIfCancellationRequested();

                var (windowResults, error) = await FetchWindowAsync(jobId, windowDays, ct);

                if (error is not null)
                {
                    response.Alerts.Add(error);
                    return response;
                }

                collected = windowResults;

                if (collected.Count >= max)
                {
                    break;
                }
            }

            collected ??= [];

            foreach (var item in collected
                .OrderByDescending(a => a.CreatedAt ?? DateTime.MinValue)
                .Take(max))
            {
                response.Data.Add(MapApplication(item));
            }

            return response;
        }

        /// <summary>
        /// Pulls every application created within the given window, walking the cursor until
        /// <c>moreDataAvailable</c> is false or the per-window page cap is hit.
        /// </summary>
        private async Task<(List<AshbyApplicationListItem> Results, AlertModel? Error)> FetchWindowAsync(string? jobId, int windowDays, CancellationToken ct)
        {
            var createdAfter = DateTime.UtcNow.AddDays(-windowDays);
            var collected = new List<AshbyApplicationListItem>();
            string? cursor = null;

            for (var page = 0; page < MaxPagesPerWindow; page++)
            {
                ct.ThrowIfCancellationRequested();

                var body = new Dictionary<string, object?>
                {
                    ["limit"] = MaxPageSize,
                    // Ashby's createdAfter is a Unix timestamp in milliseconds (number, not ISO string).
                    // ISO 8601 strings are rejected with invalid_input.
                    ["createdAfter"] = new DateTimeOffset(createdAfter, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                };

                if (!string.IsNullOrWhiteSpace(jobId))
                {
                    body["jobId"] = jobId;
                }

                if (!string.IsNullOrEmpty(cursor))
                {
                    body["cursor"] = cursor;
                }

                var listResponse = await restClient.Post<AshbyResponse<List<AshbyApplicationListItem>>>(
                    "application.list", body, queryParameters: null, includeJson: false, ct);

                var wrapper = AshbyEnvelope.Unwrap(listResponse, results => results ?? []);

                if (!wrapper.Success || wrapper.Model is null)
                {
                    logger.LogWarning("Ashby application.list failed (window {Days}d, status {StatusCode}): {Error}", windowDays, wrapper.StatusCode, wrapper.ErrorMessage);
                    return (collected, new AlertModel
                    {
                        AlertType = AlertType.Danger,
                        Message = wrapper.ErrorMessage ?? "Failed to retrieve Ashby job applications.",
                    });
                }

                collected.AddRange(wrapper.Model);

                if (listResponse.Model?.MoreDataAvailable != true || string.IsNullOrEmpty(listResponse.Model.NextCursor))
                {
                    break;
                }

                cursor = listResponse.Model.NextCursor;
            }

            return (collected, null);
        }

        private async Task<DataResponse<JobApplication>> GetSingleByApplicationId(string applicationId, CancellationToken ct)
        {
            var response = new DataResponse<JobApplication> { Data = [] };

            var body = new { applicationId };

            var infoResponse = await restClient.Post<AshbyResponse<AshbyApplicationListItem>>(
                "application.info", body, queryParameters: null, includeJson: false, ct);

            var wrapper = AshbyEnvelope.Unwrap(infoResponse, results => results);

            if (!wrapper.Success || wrapper.Model is null)
            {
                logger.LogWarning("Ashby application.info failed for {ApplicationId} (status {StatusCode}): {Error}", applicationId, wrapper.StatusCode, wrapper.ErrorMessage);
                response.Alerts.Add(new AlertModel
                {
                    AlertType = AlertType.Danger,
                    Message = wrapper.ErrorMessage ?? $"No Ashby application found for id {applicationId}.",
                });
                return response;
            }

            response.Data.Add(MapApplication(wrapper.Model));
            return response;
        }

        private static JobApplication MapApplication(AshbyApplicationListItem item)
        {
            var (firstName, lastName) = SplitName(item.Candidate?.Name);

            return new JobApplication
            {
                Id = item.Id,
                CreateDate = item.CreatedAt,
                UpdatedDate = item.UpdatedAt,
                ChangedDate = item.UpdatedAt ?? item.CreatedAt ?? default,
                Job = new BasicJob
                {
                    Id = item.Job?.Id ?? string.Empty,
                    Title = item.Job?.Title ?? string.Empty,
                },
                Candidate = new BasicCandidate
                {
                    Id = item.Candidate?.Id ?? string.Empty,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = item.Candidate?.PrimaryEmailAddress?.Value ?? string.Empty,
                },
            };
        }

        /// <summary>
        /// Ashby exposes a single <c>name</c> on the candidate. Split on the first whitespace so the
        /// dashboard's first/last columns render something sensible; single-word names fall to <c>FirstName</c>.
        /// </summary>
        private static (string FirstName, string LastName) SplitName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return (string.Empty, string.Empty);
            }

            var trimmed = name.Trim();
            var spaceIndex = trimmed.IndexOf(' ');
            if (spaceIndex < 0)
            {
                return (trimmed, string.Empty);
            }

            return (trimmed[..spaceIndex], trimmed[(spaceIndex + 1)..].TrimStart());
        }
    }
}
