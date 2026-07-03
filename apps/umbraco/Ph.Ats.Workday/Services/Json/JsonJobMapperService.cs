using Microsoft.Extensions.Logging;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Models.Json;
using Ph.SignalR.Hubs;
using System.Globalization;

namespace Ph.Ats.Workday.Services.Json
{
    /// <summary>
    /// Used for converting a Workday report entry into a model we can pass to the import
    /// </summary>
    public sealed class JsonJobMapperService : ReportMapperBase<ReportEntry>
    {
        private readonly ILogger<JsonJobMapperService> logger;
        private readonly CultureInfo dateCulture = new("en-US"); // this may vary

        public JsonJobMapperService(ILogger<JsonJobMapperService> logger, IImportHubClientService hubClientService) : base(hubClientService)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public override async Task<WorkdayImportModel?> ConvertToJobImportModelAsync(ReportEntry entry, CancellationToken cancellationToken = default)
        {
            try
            {
                var model = new WorkdayImportModel()
                {
                    Reference = entry.JobID,
                    Title = entry.JobTitle?.Trim() ?? "[No Title]",
                    Description = entry.JobDescription,
                    JobFamilyGroup = entry.Job_Function,
                    DisplayDate = ToPostingDate(entry.JobPostingStartDate, "dd/MM/yyyy", dateCulture),
                    ContractType = entry.JobType,
                    ApplicationUrl = entry.ApplyURL,
                    //Locations = ToLocations(entry)
                };

                if (string.IsNullOrEmpty(model.JobFamilyGroup))
                {
                    await hubClientService.SendWarningAlertAsync($"The job {entry.JobID} didn't have a Job Family Group", cancellationToken);
                }

                return model;
            }
            catch (Exception ex)
            {
                if (logger != null && entry != null)
                {
                    logger.LogError(ex, "Error creating JobImportModel from {JobID}: {JobTitle}", entry.JobID, entry.JobTitle);
                    await hubClientService.SendErrorAlertAsync($"Error creating JobImportModel from {entry.JobID} - {entry.JobTitle}: {ex.Message}", ex, cancellationToken);
                }

                return null;
            }
        }
    }
}
