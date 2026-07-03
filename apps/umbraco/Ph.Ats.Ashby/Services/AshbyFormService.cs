using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Ashby.HttpRest;
using Ph.Ats.Ashby.Models;
using Ph.Rest;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Service that fetches and processes Ashby job applications for the Easy Apply flow.
    /// </summary>
    public sealed class AshbyFormService : IAshbyFormService
    {
        private readonly AshbyRestClient restClient;
        private readonly AshbyTokenService tokenService;
        private readonly IOptions<AshbyConfig> config;
        private readonly ILogger<AshbyFormService> logger;

        public AshbyFormService(AshbyRestClient restClient, AshbyTokenService tokenService, IOptions<AshbyConfig> config, ILogger<AshbyFormService> logger)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets the basic job properties and application form definition for a single
        /// Ashby job from <c>jobPosting.info</c>. The same endpoint that <see cref="IAshbyJobBoardService.GetJob"/>
        /// uses, but deserialised into the form-focused <see cref="AshbyJobForm"/> shape — STJ ignores the
        /// extra job-detail properties we don't need here.
        /// </summary>
        public async Task<ResponseWrapper<AshbyJobForm>> GetJobForm(string id, CancellationToken cancellationToken = default)
        {
            var body = new { jobPostingId = id };

            var response = await restClient.Post<AshbyResponse<AshbyJobForm>>(
                "jobPosting.info", body, queryParameters: null, includeJson: false, cancellationToken);

            return AshbyEnvelope.Unwrap(response, results => results!);
        }

        /// <summary>
        /// Submits an application form via Ashby's <c>applicationForm.submit</c> endpoint as multipart/form-data.
        /// Bypasses <see cref="RestClientBase.Post{T}(string,object,System.Collections.Generic.Dictionary{string,Microsoft.Extensions.Primitives.StringValues}?,bool,CancellationToken)"/>
        /// because that helper is JSON-only.
        /// </summary>
        public async Task<ResponseWrapper<AshbySubmitResponse>> SubmitApplicationForm(AshbyApplicationFormPayload payload, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(payload);

            var uri = config.Value.ApiBaseUri.Append("applicationForm.submit");
            using var content = new MultipartFormDataContent();

            var applicationFormPart = new StringContent(payload.ApplicationFormJson, Encoding.UTF8, "application/json");
            content.Add(applicationFormPart, "applicationForm");

            var jobPostingIdPart = new StringContent(payload.JobPostingId, Encoding.UTF8);
            content.Add(jobPostingIdPart, "jobPostingId");

            foreach (var part in payload.FileParts)
            {
                var fileContent = new ByteArrayContent(part.Bytes);
                fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(part.ContentType);
                content.Add(fileContent, part.PartName, part.FileName);
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = content };
            await ApplyAuthHeader(request, cancellationToken);

            using var response = await restClient.Client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            return ParseEnvelope<AshbySubmitResponse>(response, body, uri);
        }

        /// <summary>
        /// Resolves the canonical application + candidate ids from a <c>submittedFormInstanceId</c>.
        /// </summary>
        public async Task<ResponseWrapper<AshbyApplicationInfo>> GetApplicationInfo(string submittedFormInstanceId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(submittedFormInstanceId);

            var body = new { submittedFormInstanceId };

            var response = await restClient.Post<AshbyResponse<AshbyApplicationInfo>>(
                "application.info", body, queryParameters: null, includeJson: true, cancellationToken);

            return AshbyEnvelope.Unwrap(response, results => results!);
        }

        /// <summary>
        /// Submits one survey form's answers via <c>surveySubmission.create</c>.
        /// </summary>
        public async Task<ResponseWrapper<AshbySurveySubmitResponse>> SubmitSurvey(string applicationId, string candidateId, AshbySurveyPayload survey, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
            ArgumentException.ThrowIfNullOrWhiteSpace(candidateId);
            ArgumentNullException.ThrowIfNull(survey);

            // submittedValues is an arbitrary nested object — parse the pre-serialised JSON so STJ embeds it
            // as a sub-object rather than escaping it as a string.
            using var submittedValues = JsonDocument.Parse(survey.SubmittedValuesJson);
            var body = new
            {
                applicationId,
                candidateId,
                surveyFormDefinitionId = survey.SurveyFormDefinitionId,
                submittedValues = submittedValues.RootElement
            };

            var response = await restClient.Post<AshbyResponse<AshbySurveySubmitResponse>>(
                "surveySubmission.create", body, queryParameters: null, includeJson: true, cancellationToken);

            return AshbyEnvelope.Unwrap(response, results => results ?? new AshbySurveySubmitResponse());
        }

        private async Task ApplyAuthHeader(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = await tokenService.GetAuthToken(restClient.Client, cancellationToken);
            tokenService.AddTokenToHeader(request.Headers, token);
        }

        private static ResponseWrapper<TOut> ParseEnvelope<TOut>(HttpResponseMessage response, string body, Uri requestUrl)
        {
            var wrapper = new ResponseWrapper<AshbyResponse<TOut>>
            {
                Json = body,
                JsonRequested = false,
                StatusCode = response.StatusCode,
                StatusReason = response.ReasonPhrase,
                RequestUrl = requestUrl
            };

            try
            {
                wrapper.Model = string.IsNullOrWhiteSpace(body)
                    ? null
                    : JsonSerializer.Deserialize<AshbyResponse<TOut>>(body);
                wrapper.Success = response.IsSuccessStatusCode && wrapper.Model is not null;
            }
            catch (JsonException ex)
            {
                wrapper.Success = false;
                wrapper.ErrorMessage = $"Failed to parse Ashby response: {ex.Message}";
            }

            if (!response.IsSuccessStatusCode && string.IsNullOrEmpty(wrapper.ErrorMessage))
            {
                wrapper.ErrorMessage = $"Ashby request failed with HTTP {(int)response.StatusCode} {response.ReasonPhrase}.";
            }

            return AshbyEnvelope.Unwrap(wrapper, results => results!);
        }
    }
}
