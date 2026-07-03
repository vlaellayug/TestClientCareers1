using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.Icims.HttpRest;
using Ph.Ats.Icims.Models;
using Ph.Rest;

namespace Ph.Ats.Icims.Services
{
    /// <summary>
    /// Default <see cref="IIcimsApplicationService"/> backed by the OAuth-authenticated
    /// <see cref="IcimsRestClient"/>. Uses the shared client for JSON traffic and a
    /// directly-constructed request for the binary resume PATCH.
    /// </summary>
    public sealed class IcimsApplicationService : IIcimsApplicationService
    {
        private static readonly JsonSerializerOptions PersonSerializerOptions = new()
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };

        private readonly IcimsRestClient client;
        private readonly IcimsOAuthTokenService tokenService;
        private readonly IcimsConfig config;
        private readonly ILogger<IcimsApplicationService> logger;

        public IcimsApplicationService(
            IcimsRestClient client,
            IcimsOAuthTokenService tokenService,
            IOptions<IcimsConfig> configOptions,
            ILogger<IcimsApplicationService> logger)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            this.tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            this.config = configOptions?.Value ?? throw new ArgumentNullException(nameof(configOptions));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // Match the person-payload JsonSerializerOptions used by the manual binary PATCH
            // and the rest client's generic Send<T> so we don't accidentally drop null members
            // from JsonExtensionData.
            client.JsonSerializerOptions = PersonSerializerOptions;
        }

        public async Task<IcimsCandidateRef?> GetPersonByEmailAsync(string email, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(email);

            var queryParameters = new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase)
            {
                ["email"] = email,
                ["fields"] = "id,firstname,lastname,email,folder"
            };

            var response = await client.Get<IcimsCandidateRef>("/people/by-email", queryParameters, includeJson: false, cancellationToken: ct);

            if (response.Success)
            {
                return response.Model;
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            logger.LogWarning("iCIMS GET /people/by-email returned {Status} for {Email}: {Error}", response.StatusCode, email, response.ErrorMessage);
            throw new IcimsApplicationServiceException(
                (int)response.StatusCode,
                response.ErrorMessage ?? $"iCIMS returned {response.StatusCode} when looking up candidate by email.");
        }

        public async Task<IcimsCandidateRef> CreatePersonAsync(IcimsPersonPayload payload, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(payload);

            // We use the manual path here (rather than RestClientBase.Post<T>) because we need to
            // read the Location response header — iCIMS returns 201 + Location: .../people/{id} with
            // no body, and the rest client doesn't surface response headers. UriExtensions.Append is
            // the canonical join used by RestClientBase — it tolerates trailing/leading slashes on
            // both sides, unlike new Uri(base, relative) which collapses the last base segment.
            var uri = config.ApiBaseUri.Append("people");
            var requestBody = JsonSerializer.Serialize(payload, PersonSerializerOptions);
            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = new StringContent(requestBody, System.Text.Encoding.UTF8, "application/json")
            };

            await AttachBearerAsync(request, ct);

            using var response = await client.Client.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);

            if (response.StatusCode == HttpStatusCode.Conflict
                || (response.StatusCode == HttpStatusCode.BadRequest && await IsDuplicateEmailAsync(response, ct)))
            {
                throw new IcimsDuplicateEmailException(
                    payload.Email ?? string.Empty,
                    $"iCIMS reported an existing person profile for email '{payload.Email}'.");
            }

            if (!response.IsSuccessStatusCode)
            {
                var body = await SafeReadBodyAsync(response, ct);
                // Log both directions on error so we can match the iCIMS rejection to the property
                // it disliked. iCIMS' generic 400 / errorCode 33 doesn't name the field.
                logger.LogWarning(
                    "iCIMS POST /people returned {Status}. Request body: {RequestBody}. Response body: {ResponseBody}",
                    response.StatusCode, requestBody, body);
                throw new IcimsApplicationServiceException(
                    (int)response.StatusCode,
                    $"iCIMS returned {response.StatusCode} when creating the candidate.");
            }

            var personId = ParseIdFromLocation(response.Headers.Location);
            if (personId is null)
            {
                throw new IcimsApplicationServiceException(
                    (int)response.StatusCode,
                    "iCIMS did not return a Location header pointing at the created candidate.");
            }

            return new IcimsCandidateRef
            {
                Id = personId.Value,
                Email = payload.Email,
                FirstName = payload.FirstName,
                LastName = payload.LastName
            };
        }

        public async Task UploadResumeAsync(long personId, IcimsResumeFile file, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(file);

            var uri = config.ApiBaseUri.Append($"people/{personId.ToString(CultureInfo.InvariantCulture)}/fields/resume/binary");

            // iCIMS rejects bare application/octet-stream with 415 "No operation matching request path"
            // on this tenant. The documented contract is multipart/form-data with a single file part
            // whose Content-Disposition carries the filename. The notebook lists octet-stream as a
            // per-tenant override, but DiDi's sandbox/prod tenants enforce the standard multipart
            // envelope — see PR discussion / iCIMS support ticket.
            var fileName = SanitiseFileName(file.FileName);
            var fileContent = new ByteArrayContent(file.Bytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            fileContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
            {
                Name = "\"file\"",
                FileName = $"\"{fileName}\""
            };

            var multipart = new MultipartFormDataContent();
            multipart.Add(fileContent);

            using var request = new HttpRequestMessage(HttpMethod.Patch, uri)
            {
                Content = multipart
            };

            await AttachBearerAsync(request, ct);

            using var response = await client.Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

            if (response.StatusCode == HttpStatusCode.NoContent || response.IsSuccessStatusCode)
            {
                return;
            }

            var body = await SafeReadBodyAsync(response, ct);
            logger.LogWarning("iCIMS PATCH resume binary returned {Status} for person {PersonId}: {Body}", response.StatusCode, personId, body);
            throw new IcimsApplicationServiceException(
                (int)response.StatusCode,
                $"iCIMS returned {response.StatusCode} when uploading the candidate resume.");
        }

        public async Task<long> CreateWorkflowAsync(IcimsWorkflowPayload payload, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(payload);

            var uri = config.ApiBaseUri.Append("applicantworkflows");
            var requestBody = JsonSerializer.Serialize(payload, PersonSerializerOptions);
            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = new StringContent(requestBody, System.Text.Encoding.UTF8, "application/json")
            };

            await AttachBearerAsync(request, ct);

            using var response = await client.Client.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);

            if (response.StatusCode == HttpStatusCode.Conflict
                || (response.StatusCode == HttpStatusCode.BadRequest && await IsAlreadyAppliedAsync(response, ct)))
            {
                throw new IcimsAlreadyAppliedException(
                    $"iCIMS reports candidate {payload.AssociatedProfile} has already applied to job {payload.BaseProfile}.");
            }

            if (!response.IsSuccessStatusCode)
            {
                var body = await SafeReadBodyAsync(response, ct);
                logger.LogWarning(
                    "iCIMS POST /applicantworkflows returned {Status}. Request body: {RequestBody}. Response body: {ResponseBody}",
                    response.StatusCode, requestBody, body);
                throw new IcimsApplicationServiceException(
                    (int)response.StatusCode,
                    $"iCIMS returned {response.StatusCode} when creating the recruiting workflow entry.");
            }

            var workflowId = ParseIdFromLocation(response.Headers.Location);
            if (workflowId is null)
            {
                throw new IcimsApplicationServiceException(
                    (int)response.StatusCode,
                    "iCIMS did not return a Location header pointing at the created workflow.");
            }

            return workflowId.Value;
        }

        private async Task AttachBearerAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var token = await tokenService.GetAuthToken(client.Client, ct);
            if (!token.IsValid)
            {
                throw new IcimsApplicationServiceException(401, "iCIMS OAuth token is invalid; check ClientId / ClientSecret / Audience / OAuthUrl.");
            }

            tokenService.AddTokenToHeader(request.Headers, token);
        }

        private static long? ParseIdFromLocation(Uri? location)
        {
            if (location is null)
            {
                return null;
            }

            var segments = location.Segments;
            for (var i = segments.Length - 1; i >= 0; i--)
            {
                var segment = segments[i].TrimEnd('/');
                if (long.TryParse(segment, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                {
                    return id;
                }
            }
            return null;
        }

        private static string SanitiseFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return "resume.pdf";
            }

            // Strip path separators and quotes to keep the Content-Disposition header well-formed.
            var safe = Path.GetFileName(fileName).Replace("\"", string.Empty).Trim();
            return string.IsNullOrWhiteSpace(safe) ? "resume.pdf" : safe;
        }

        private static async Task<string> SafeReadBodyAsync(HttpResponseMessage response, CancellationToken ct)
        {
            try
            {
                return response.Content == null ? string.Empty : await response.Content.ReadAsStringAsync(ct);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static async Task<bool> IsDuplicateEmailAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await SafeReadBodyAsync(response, ct);
            return !string.IsNullOrWhiteSpace(body)
                && (body.Contains("duplicate", StringComparison.OrdinalIgnoreCase)
                    || body.Contains("already exists", StringComparison.OrdinalIgnoreCase));
        }

        private static async Task<bool> IsAlreadyAppliedAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await SafeReadBodyAsync(response, ct);
            return !string.IsNullOrWhiteSpace(body)
                && (body.Contains("already applied", StringComparison.OrdinalIgnoreCase)
                    || body.Contains("existing application", StringComparison.OrdinalIgnoreCase));
        }
    }
}
