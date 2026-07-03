using Microsoft.Extensions.Logging;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Services;
using Ph.BasePackage.Models;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;

namespace Ph.Import.Ats.CompositeAts.Mappers
{
    /// <summary>
    /// Used to fetch and map jobs from Workday for the Composite ATS import
    /// </summary>
    /// <remarks>This is just an example - it will need modifying</remarks>
    public class WorkdayMapper
    {
        private readonly IWorkdayJobService workdayJobService;
        private readonly ILogger<WorkdayMapper> logger;
        private readonly IImportHubClientService hubClientService;

        public WorkdayMapper(IWorkdayJobService workdayJobService, ILogger<WorkdayMapper> logger, IImportHubClientService hubClientService)
        {
            this.workdayJobService = workdayJobService;
            this.logger = logger;
            this.hubClientService = hubClientService;
        }


        /// <summary>
        /// Fetches the Workday jobs from the ATS and then maps them to the response list of import models
        /// </summary>
        public async Task FetchAndMapJobs(DataResponse<CompositeImportModel> importResponse, CancellationToken cancellationToken = default)
        {
            var atsResponse = await workdayJobService.GetAllJobs(cancellationToken);

            if (atsResponse.HasData)
            {
                await hubClientService.SendInfoAlertAsync("Mapping Workday jobs...", cancellationToken);
                var models = await Task.WhenAll(atsResponse.Data.Select(j => CreateImportModelFromAsync(j, importResponse, cancellationToken)));
                importResponse.Data?.AddRange(models.WhereNotNull());
            }
            else
            {
                await hubClientService.SendErrorAlertAsync("Error fetching jobs from Workday....", cancellationToken: cancellationToken);
                importResponse.Alerts.AddRange(atsResponse.Alerts);
            }
        }

        /// <summary>
        /// Creates an individual standard import model from the Workday job by mapping the fields
        /// </summary>
        /// <param name="j">The Workday job</param>
        /// <param name="response">The response to add any alerts to</param>
        /// <returns></returns>
        private async Task<CompositeImportModel?> CreateImportModelFromAsync(WorkdayImportModel j, DataResponse<CompositeImportModel> response, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return new CompositeImportModel()
                {
                    AtsName = "Workday",
                    ApplicationUrl = j.ApplicationUrl,
                    ContractType = j.ContractType,
                    Description = j.Description,
                    DisplayDate = j.DisplayDate,
                    Identifier = j.Identifier,
                    Reference = j.Reference,
                    Remote = j.Remote,
                    Title = j.Title,
                    Teams = new List<string>() { j.JobFamilyGroup ?? string.Empty },
                    Locations = j.Locations.Select(l => new AzureJobLocation() { Identifier = l.Name, City = l.City, Region = l.Region, Country = l.Country }).ToList(),
                    WorkType = j.WorkType
                };
            }
            catch (Exception ex)
            {
                var alert = new AlertModel(AlertType.Danger, $"Error creating Workday job {j.Title} ({j.Identifier}) - {ex.Message} - it will be skipped.");
                logger.LogError(ex, alert.Message);
                response.Alerts.Add(alert);
                await hubClientService.SendAlertAsync(alert, cancellationToken);
                return null;
            }
        }
    }
}
