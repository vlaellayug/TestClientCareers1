using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Api.Gem.HttpRest;
using Ph.EasyApply.Api.Gem.Models;
using Ph.EasyApply.Api.Models;
using Ph.Rest;

namespace Ph.EasyApply.Api.Gem.Services
{
    /// <summary>
    /// Used to create a candidate within GEM
    /// </summary>
    public sealed class GemCandidateService : ICandidateCrmService
    {
        private readonly GemRestClient gemRestClient;
        private readonly GemUserService gemUserService;
        private readonly IOptions<GemConfig> config;
        private readonly ILogger<GemCandidateService> logger;
        private static bool? _loggedConfigurationError;

        public GemCandidateService(GemRestClient gemRestClient, GemUserService gemUserService, IOptions<GemConfig> config, ILogger<GemCandidateService> logger)
        {
            this.gemRestClient = gemRestClient;
            this.gemUserService = gemUserService;
            this.config = config;
            this.logger = logger;

            if (_loggedConfigurationError.HasValue && !config.Value.IsConfigured())
            {
                _loggedConfigurationError = true;
                logger.LogError("Gem API: Gem configuration is not correctly set. Please ensure it is set in appSettings config.");
            }
        }

        /// <summary>
        /// Creates a new GEM candidate via the API
        /// </summary>
        /// <param name="candidate">The candidate to create</param>
        /// <returns>A response</returns>
        public async Task<ResponseWrapper<GemCandidate, GemErrorModel>> CreateNewCandidateAsync(GemCandidateCreate candidate, CancellationToken ct = default)
        {
            var response = await gemRestClient.Post<GemCandidate, GemErrorModel>("/candidates", candidate, cancellationToken: ct);

            if (response.Success)
            {
                logger.LogInformation("Candidate created successfully in Gem: {candidate}", response.Model);
            }
            else
            {
                logger.LogError("Candidate creation error in Gem: Error: {error}, Candidate {candidate}", response.ErrorModel, candidate);
            }

            return response;
        }

        /// <summary>
        /// Sends candidate data to GEM via API from the form data passed to it
        /// </summary>
        /// <param name="candidate">The candidate data</param>
        /// <param name="ct">Optional cancellation token</param>
        /// <returns>A response</returns>
        public async Task<CrmResponse> SendCandidateToCrmAsync(CandidateModel candidate, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var crmResponse = new CrmResponse();

            if (_loggedConfigurationError.HasValue && _loggedConfigurationError.Value == true)
            {
                crmResponse.Success = false;
                crmResponse.Message = "Gem API: Gem configuration is not correctly set. Please ensure it is set in appSettings config.";
                crmResponse.StatusCode = 500;
                return crmResponse;
            }

            if (candidate == null)
            {
                crmResponse.Success = false;
                crmResponse.Message = "Gem API: Candidate data is null";
                crmResponse.StatusCode = 400;
                return crmResponse;
            }

            if (!candidate.HasEmailAddress())
            {
                crmResponse.Success = false;
                crmResponse.Message = "Gem API: Candidate email address is invalid";
                crmResponse.StatusCode = 400;
                return crmResponse;
            }

            var gemUserId = await gemUserService.GetUserIdForApi(ct); // API creation requests require a valid Gem User Id for the CreatedBy field

            if (gemUserId == null)
            {
                crmResponse.Success = false;
                crmResponse.Message = "Gem API: Gem user ID is not configured for API requests. Please ensure it is set in config.";
                crmResponse.StatusCode = 401;
                return crmResponse;
            }

            if (string.IsNullOrEmpty(candidate.Company) && candidate.WorkExperience != null && candidate.WorkExperience.Count > 0)
            {
                candidate.Company = candidate.WorkExperience.OrderByDescending(w => w.CurrentlyWorkHere).First().Company; // use work experience if not set explicitly
            }

            var gemCandidate = new GemCandidateCreate
            {
                FirstName = candidate.FirstName,
                LastName = candidate.LastName,
                Emails =
                [
                    new Email
                    {
                        EmailAddress = candidate.EmailAddress!,
                        IsPrimary = true
                    }
                ],
                Company = candidate.Company,
                Title = candidate.Title,
                PhoneNumber = candidate.PhoneNumber,
                Location = $"{candidate.Location.City} {candidate.Location.PostCode} {candidate.Location.Country}".CompactWhitespace(),
                School = candidate.EducationExperience?.FirstOrDefault()?.SchoolName,
                CreatedBy = gemUserId
            };

            if (candidate.SocialLinks != null && candidate.SocialLinks.Count > 0)
            {
                gemCandidate.ProfileUrls = candidate.SocialLinks?.Where(l => !string.IsNullOrEmpty(l.Url)).Select(link => link.Url!).ToList() ?? [];
            }

            var gemResponse = await CreateNewCandidateAsync(gemCandidate, ct);

            if (gemResponse.Success)
            {
                crmResponse.Success = true;
                crmResponse.Message = "Candidate data sent to CRM successfully";
                crmResponse.StatusCode = 200;
                crmResponse.CandidateId = gemResponse.Model.Id;
            }
            else
            {
                crmResponse.Success = false;
                crmResponse.Message = "Failed to send candidate data to CRM: " + gemResponse.ErrorMessage;
                crmResponse.StatusCode = (int)gemResponse.StatusCode;
            }

            return crmResponse;
        }

        /// <summary>
        /// Gets whether the service is configured and should be used
        /// </summary>
        public bool IsConfigured() => config.Value.IsConfigured();
    }
}
