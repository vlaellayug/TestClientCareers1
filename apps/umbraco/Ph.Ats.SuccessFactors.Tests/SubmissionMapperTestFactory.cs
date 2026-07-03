using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.EasyApply;

namespace Ph.Ats.SuccessFactors.Tests
{
    /// <summary>
    /// Test helper for constructing <see cref="SuccessFactorsApplicationSubmissionMapper"/> with
    /// an empty extras config (so tests reflect the default no-tenant-extras behaviour).
    /// </summary>
    internal static class SubmissionMapperTestFactory
    {
        public static SuccessFactorsApplicationSubmissionMapper Create(SuccessFactorsExtraFieldsConfig? extras = null)
        {
            return new SuccessFactorsApplicationSubmissionMapper(
                Options.Create(extras ?? new SuccessFactorsExtraFieldsConfig()),
                NullLogger<SuccessFactorsApplicationSubmissionMapper>.Instance);
        }
    }
}
