using Microsoft.Extensions.Logging;
using Ph.EasyApply.Api.Models;

namespace Ph.EasyApply.Api.Gem.Services
{
    /// <summary>
    /// Fake / mock CRM service that does nothing except return a success response.
    /// Useful for local/dev/test environments.
    /// </summary>
    public sealed class FakeCandidateCrmService : ICandidateCrmService
    {
        private readonly ILogger<FakeCandidateCrmService> logger;

        public FakeCandidateCrmService(ILogger<FakeCandidateCrmService> logger)
        {
            this.logger = logger;
        }

        public bool IsConfigured() => true;

        public Task<CrmResponse> SendCandidateToCrmAsync(CandidateModel candidate, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            // NOTE: Intentionally does not validate candidate. It's a no-op service.

            logger.LogInformation("Fake CRM: Pretending to send candidate to CRM. Candidate: {Candidate}", candidate?.ToString() ?? "<null>");

            var response = new CrmResponse
            {
                Success = true,
                StatusCode = 200,
                Message = "Fake CRM: success (no-op)",
                CandidateId = $"fake-{Guid.NewGuid():N}"
            };

            return Task.FromResult(response);
        }
    }
}
