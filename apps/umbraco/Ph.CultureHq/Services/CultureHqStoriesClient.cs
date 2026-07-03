using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.ContentApi.Contracts.Models.CultureHq;
using Ph.CultureHq.HttpRest;
using Ph.CultureHq.Models;

namespace Ph.CultureHq.Services
{
    /// <summary>
    /// Default <see cref="ICultureHqStoriesClient"/> implementation backed by
    /// <see cref="CultureHqRestClient"/>.
    /// </summary>
    /// <remarks>
    /// The organisation is always taken from configuration (never from the caller). No
    /// response caching is introduced, honouring the feed's <c>Cache-Control: no-store</c>.
    /// Transient errors and 429s are backed off at the transport layer by the configured
    /// retry policy; any 429 that still surfaces is reported as <see cref="CultureHqOutcome.RateLimited"/>.
    /// </remarks>
    public sealed class CultureHqStoriesClient : ICultureHqStoriesClient
    {
        private const string ApprovedStoriesPath = "/api/partner/approved-stories";
        private const int DefaultLimit = 20;
        private const int MinLimit = 1;
        private const int MaxLimit = 50;

        private readonly CultureHqRestClient restClient;
        private readonly IOptions<CultureHqConfig> config;
        private readonly ILogger<CultureHqStoriesClient> logger;

        public CultureHqStoriesClient(CultureHqRestClient restClient, IOptions<CultureHqConfig> config, ILogger<CultureHqStoriesClient> logger)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<CultureHqStoriesResult> GetApprovedStoriesAsync(
            string? query,
            int limit,
            string? cursor,
            CancellationToken cancellationToken = default)
        {
            var clampedLimit = ClampLimit(limit);

            var parameters = new Dictionary<string, StringValues>
            {
                ["organization"] = config.Value.Organization ?? string.Empty,
                ["limit"] = clampedLimit.ToString(),
                ["includeTranscriptWords"] = "false",
            };

            if (!string.IsNullOrWhiteSpace(query))
            {
                parameters["query"] = query;
            }

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                parameters["cursor"] = cursor;
            }

            var response = await restClient.Get<ApprovedStoriesResponse, CultureHqError>(
                ApprovedStoriesPath, parameters, cancellationToken: cancellationToken);

            if (response.Success && response.Model != null)
            {
                var stories = response.Model.Stories.Select(MapStory).ToList();
                return CultureHqStoriesResult.Ok(stories, response.Model.Pagination);
            }

            return MapFailure(response.StatusCode, response.ErrorModel);
        }

        private static int ClampLimit(int limit) =>
            limit is < MinLimit or > MaxLimit ? DefaultLimit : limit;

        private CultureHqStoriesResult MapFailure(HttpStatusCode statusCode, CultureHqError? error)
        {
            var code = error?.Error;
            var message = error?.Message;

            var outcome = statusCode switch
            {
                HttpStatusCode.BadRequest when code == "invalid_organization" => CultureHqOutcome.InvalidOrganization,
                HttpStatusCode.BadRequest => CultureHqOutcome.InvalidQuery,
                HttpStatusCode.Unauthorized => CultureHqOutcome.Unauthorized,
                HttpStatusCode.TooManyRequests => CultureHqOutcome.RateLimited,
                >= HttpStatusCode.InternalServerError => CultureHqOutcome.ServerError,
                _ => CultureHqOutcome.TransportError,
            };

            // X-RateLimit-Reset is not currently exposed by the shared REST wrapper; for v1
            // we log the rate-limit event and surface the outcome without the reset time.
            logger.LogWarning("CultureHq approved-stories call failed: {Outcome} (HTTP {StatusCode}, code {Code})", outcome, (int)statusCode, code ?? "n/a");

            return CultureHqStoriesResult.Failure(outcome, message ?? code);
        }

        private static Story MapStory(StoryDto dto) => new()
        {
            Id = dto.Id,
            Title = dto.Title,
            Status = dto.Status,
            Author = dto.Author,
            Campaign = MapCampaign(dto.Campaign),
            Prompt = dto.Prompt,
            Body = dto.Body,
            Transcript = dto.Transcript,
            Tags = dto.Tags,
            BodyTags = dto.BodyTags.Select(MapBodyTag).ToList(),
            Media = MapMedia(dto.Media),
        };

        private static Campaign? MapCampaign(CampaignDto? dto) => dto is null
            ? null
            : new Campaign { Id = dto.Id, Name = dto.Name, Purpose = dto.Purpose };

        private static BodyTag MapBodyTag(BodyTagDto dto) =>
            new() { Type = dto.Type, EntityId = dto.EntityId, Name = dto.Name };

        private static Media? MapMedia(MediaDto? dto) => dto is null
            ? null
            : new Media
            {
                Type = dto.Type,
                ThumbnailUrl = dto.ThumbnailUrl,
                ListThumbnailUrl = dto.ListThumbnailUrl,
                VideoUrl = dto.VideoUrl,
                ImageUrl = dto.ImageUrl,
                Images = dto.Images.Select(i => new MediaImage { Url = i.Url, Caption = i.Caption }).ToList(),
                DurationSeconds = dto.DurationSeconds,
                Width = dto.Width,
                Height = dto.Height,
            };
    }
}
