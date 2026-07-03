using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Logging.Composing;
using Ph.EasyApply.Api.Logging.Models;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.EasyApply.Api.Logging.Controllers
{
    /// <summary>
    /// Test controller for seeding ATS application log data and manually triggering maintenance.
    /// Only available in development environments to assist with testing and demonstration of the logging system.
    /// </summary>
    [Route("umbraco/api/testlogging")]
    [ApiController]
    public class TestLoggingApiController : ControllerBase
    {
        private readonly IApplicationLogMaintenanceService _maintenanceService;
        private readonly IScopeProvider _scopeProvider;
        private readonly IWebHostEnvironment _env;

        public TestLoggingApiController(IApplicationLogMaintenanceService maintenanceService, IScopeProvider scopeProvider, IWebHostEnvironment env)
        {
            _maintenanceService = maintenanceService;
            _scopeProvider = scopeProvider;
            _env = env;
        }

        [HttpPost("generate-full-dataset")]
        public async Task<IActionResult> GenerateFullDataset([FromQuery] int monthsBack = 12, [FromQuery] int recordsPerMonth = 500, [FromQuery] int retentionDays = 45)
        {
            if (!_env.IsDevelopment()) return Forbid("Only available in development environments.");

            var totalTargetRecords = monthsBack * recordsPerMonth;
            var now = DateTime.UtcNow;
            var daysBack = monthsBack * 30;

            // 1. RESET
            using (var scope = _scopeProvider.CreateScope())
            {
                scope.Database.Execute($"TRUNCATE TABLE {ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName}");
                scope.Database.Execute($"TRUNCATE TABLE {ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName}");
                scope.Database.Execute($"TRUNCATE TABLE {ApplicationLoggingConfig.ApplicationLogTableName}");

                scope.Complete();
            }

            // 2. SEED (Session-based generation)
            var random = new Random();
            var jobIds = new[] { "JOB-001", "JOB-002", "JOB-003", "JOB-004", "JOB-005" };
            var langCodes = new[] { "en_US", "en_GB", "es", "fr" };
            var errorCodes = Enum.GetNames(typeof(ApplicationSubmissionErrorCode));

            var entries = new List<ApplicationLogEntry>();

            while (entries.Count < totalTargetRecords)
            {
                // Define the session
                var submissionGroupId = Guid.NewGuid().ToString("N");
                var jobId = jobIds[random.Next(jobIds.Length)];
                var jobRef = $"REF-{jobId.Split('-')[1]}";
                var lang = langCodes[random.Next(langCodes.Length)];

                // Spread sessions across the historical timeline
                var randomDaysAgo = random.NextDouble() * daysBack;
                var sessionStartTime = now.AddDays(-randomDaysAgo);

                // Determine "User Behavior"
                var roll = random.NextDouble();
                int attemptsInSession;
                bool eventuallySucceeds;

                if (roll < 0.70) // 70% Happy Path: 1 attempt, 1 success
                {
                    attemptsInSession = 1;
                    eventuallySucceeds = true;
                }
                else if (roll < 0.90) // 20% Persistent User: 2-4 attempts, final success
                {
                    attemptsInSession = random.Next(2, 5);
                    eventuallySucceeds = true;
                }
                else // 10% Frustrated User: 1-3 attempts, all errors (Abandoned)
                {
                    attemptsInSession = random.Next(1, 4);
                    eventuallySucceeds = false;
                }

                for (int i = 1; i <= attemptsInSession; i++)
                {
                    // Within a session, attempts happen minutes apart
                    var attemptTime = sessionStartTime.AddMinutes(i * random.Next(1, 5));

                    // Last attempt is success if eventuallySucceeds is true; others are errors
                    bool isLastAttempt = (i == attemptsInSession);
                    bool isSuccess = isLastAttempt && eventuallySucceeds;
                    var errorCode = isSuccess ? null : errorCodes[random.Next(errorCodes.Length)];

                    entries.Add(new ApplicationLogEntry
                    {
                        ApplicationId = Guid.NewGuid().ToString("N"),
                        JobId = jobId,
                        JobRef = jobRef,
                        LangCode = lang,
                        ApplyDateUtc = attemptTime,
                        Status = isSuccess ? "S" : "E",
                        SubmissionGroupId = submissionGroupId,
                        ErrorCode = errorCode,
                        ErrorMessage = isSuccess ? null : GenerateRandomErrorMessage(jobId, errorCode!, random),
                        UpstreamStatus = isSuccess ? null : (random.NextDouble() > 0.5 ? 429 : 500)
                    });
                }
            }

            // 3. BULK INSERT
            using (var scope = _scopeProvider.CreateScope())
            {
                // Inserting in chunks if the list is massive
                scope.Database.InsertBulk(entries);
                scope.Complete();
            }

            // 4. AGGREGATE & PURGE (same as before)
            var thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            for (int i = 1; i <= monthsBack; i++)
            {
                await _maintenanceService.AggregateMonthAsync(thisMonthStart.AddMonths(-i), thisMonthStart.AddMonths(-i + 1));
            }

            var purgedRows = await _maintenanceService.PurgeWithRetentionAsync(retentionDays);

            return Ok(new
            {
                Message = "Session-clustered data generated!",
                TotalRecords = entries.Count,
                UniqueSessions = entries.Select(x => x.SubmissionGroupId).Distinct().Count(),
                Purged = purgedRows
            });
        }

        private static string GenerateRandomErrorMessage(string jobId, string errorCode, Random random)
        {
            // Map the string back to the Enum to make the switch cleaner
            if (!Enum.TryParse<ApplicationSubmissionErrorCode>(errorCode, out var code))
            {
                code = ApplicationSubmissionErrorCode.Unexpected;
            }

            return code switch
            {
                ApplicationSubmissionErrorCode.InvalidRequest => random.Next(3) switch
                {
                    0 => $"{{\"status\":400,\"error\":\"Validation failed for {jobId}. The field 'MobilePhone' must be in international format (e.g. +44).\"}}",
                    1 => $"{{\"status\":400,\"error\":\"Field 'Postcode' does not match the expected format for country 'GB'.\"}}",
                    _ => "Error: The 'SalaryExpectation' field must be a numeric value. Provided: 'negotiable'."
                },

                ApplicationSubmissionErrorCode.EmptyPayload => random.Next(2) switch
                {
                    0 => "{\"status\":400,\"error\":\"The request body is empty. Please ensure the candidate JSON object is provided.\"}",
                    _ => "Bad Request: No binary data found for attachment 'CV.pdf'."
                },

                ApplicationSubmissionErrorCode.InvalidJson =>
                    "{\"status\":400,\"error\":\"Malformed JSON: Unexpected character encountered while parsing value: <. Path '', line 0, position 0.\"}",

                ApplicationSubmissionErrorCode.CandidateMissing =>
                    $"{{\"status\":422,\"error\":\"Candidate unique identifier is missing. Processing of application for job {jobId} cannot continue.\"}}",

                ApplicationSubmissionErrorCode.UpstreamSubmitFailed => random.Next(3) switch
                {
                    0 => $"<error><code>503</code><msg>The {jobId} ATS integration service is temporarily unavailable.</msg></error>",
                    1 => "{\"status\":502,\"error\":\"Bad Gateway: The remote server at 'api.workday.com' failed to respond.\"}",
                    _ => "Upstream error: 500 Internal Server Error. The ATS could not store the attachment due to storage quota limits."
                },

                ApplicationSubmissionErrorCode.Unexpected or _ => random.Next(3) switch
                {
                    0 => "System.NullReferenceException: Object reference not set to an instance of an object at Ph.EasyApply.Api.SubmissionProcessor.Execute()",
                    1 => "{\"status\":429,\"error\":\"Rate limit exceeded. Too many requests for JobId " + jobId + " in the last 60 seconds.\"}",
                    _ => "An unhandled exception occurred during the finalization of the application payload."
                }
            };
        }

        [HttpPost("seed")]
        public async Task<IActionResult> SeedData([FromQuery] int count = 1000, [FromQuery] int daysBack = 90)
        {
            if (!_env.IsDevelopment()) return Forbid("Only available in development environments.");

            int randomJobCount = 100;

            var random = new Random();
            var jobIds = new List<string>(randomJobCount);
            var langCodes = new[] { "en_US", "en_GB", "es", "fr" };
            var errorCodes = Enum.GetNames(typeof(ApplicationSubmissionErrorCode));

            for (int i = 0; i < randomJobCount; i++)
            {
                jobIds[i] = $"JOB-{i + 1:D3}";
            }

            var now = DateTime.UtcNow;
            var entries = new List<ApplicationLogEntry>();

            for (int i = 0; i < count; i++)
            {
                // Randomize a date between 'daysBack' ago and now
                var randomDaysAgo = random.NextDouble() * daysBack;
                var applyDate = now.AddDays(-randomDaysAgo);

                // 85% success rate
                var isSuccess = random.NextDouble() > 0.15;
                var jobId = jobIds[random.Next(jobIds.Count)];
                var errorCode = isSuccess ? null : errorCodes[random.Next(errorCodes.Length)];

                var entry = new ApplicationLogEntry
                {
                    ApplicationId = Guid.NewGuid().ToString("N"),
                    JobId = jobId,
                    JobRef = $"REF-{jobId.Split('-')[1]}",
                    LangCode = langCodes[random.Next(langCodes.Length)],
                    ApplyDateUtc = applyDate,
                    Status = isSuccess ? "S" : "E",
                    SubmissionGroupId = Guid.NewGuid().ToString("N"),
                    ErrorCode = isSuccess ? null : errorCodes[random.Next(errorCodes.Length)],
                    ErrorMessage = isSuccess ? null : errorCode,
                    UpstreamStatus = isSuccess ? null : (random.NextDouble() > 0.5 ? 429 : 500)
                };

                entries.Add(entry);
            }

            // Bulk insert using a single scope for performance
            using (var scope = _scopeProvider.CreateScope())
            {
                // We use NPoco's InsertBulk for speed so we don't open 1000 individual transactions
                scope.Database.InsertBulk(entries);
                scope.Complete();
            }

            return Ok(new { Message = $"Successfully seeded {count} application log records spanning the last {daysBack} days." });
        }

        [HttpPost("run-maintenance")]
        public async Task<IActionResult> RunMaintenance([FromQuery] int retentionDays = 45)
        {
            if (!_env.IsDevelopment()) return Forbid();

            // 1. Force the aggregation of the PREVIOUS month
            await _maintenanceService.AggregatePreviousMonthAsync();

            // Optional: If you want to force aggregate the CURRENT month (just to see data for this month in the tables)
            // you can uncomment this, though your production logic restricts aggregating unclosed months:
            // var startOfThisMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            // await _maintenanceService.AggregateMonthAsync(startOfThisMonth.AddMonths(-2), startOfThisMonth.AddMonths(-1));

            // 2. Run the purge retention
            var deletedRows = await _maintenanceService.PurgeWithRetentionAsync(retentionDays);

            return Ok(new
            {
                Message = "Maintenance executed manually.",
                PurgedRows = deletedRows,
                RetentionDaysUsed = retentionDays
            });
        }

        [HttpPost("aggregate-history")]
        public async Task<IActionResult> AggregateHistory([FromQuery] int monthsBack = 12)
        {
            if (!_env.IsDevelopment()) return Forbid();

            var now = DateTime.UtcNow;
            var thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var aggregatedCount = 0;

            // Walk backward month by month
            for (int i = 1; i <= monthsBack; i++)
            {
                var start = thisMonthStart.AddMonths(-i);
                var end = start.AddMonths(1);

                await _maintenanceService.AggregateMonthAsync(start, end);
                aggregatedCount++;
            }

            return Ok(new { Message = $"Successfully aggregated the last {aggregatedCount} historical months." });
        }

        [HttpPost("reset")]
        public IActionResult ResetData()
        {
            if (!_env.IsDevelopment()) return Forbid("Only available in development environments.");

            using (var scope = _scopeProvider.CreateScope())
            {
                scope.Database.Execute($"TRUNCATE TABLE {ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName}");
                scope.Database.Execute($"TRUNCATE TABLE {ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName}");
                scope.Database.Execute($"TRUNCATE TABLE {ApplicationLoggingConfig.ApplicationLogTableName}");

                scope.Complete();
            }

            return Ok(new { Message = "All application logging tables have been successfully truncated and reset." });
        }
    }
}
