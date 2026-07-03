using Microsoft.Extensions.Logging;
using Ph.Ats.SmartRecruiters.Models.Json.Posting;
using Ph.Ats.SmartRecruiters.Services;
using Ph.BasePackage.Models;
using Ph.SignalR.Hubs;

namespace Ph.Import.Ats.CompositeAts.Mappers
{
    /// <summary>
    /// Used to fetch and map jobs from SmartRecruiters for the Composite ATS import
    /// </summary>
    /// <remarks>This is just an example - it will need modifying</remarks>
    public class SmartMapper
    {
        private readonly PostingService smartPostingService;
        private readonly ILogger<SmartMapper> logger;
        private readonly IImportHubClientService hubClientService;

        public SmartMapper(PostingService smartPostingService, ILogger<SmartMapper> logger, IImportHubClientService hubClientService)
        {
            this.smartPostingService = smartPostingService;
            this.logger = logger;
            this.hubClientService = hubClientService;
        }

        /// <summary>
        /// Fetches the SmartRecruiters jobs from the ATS and then maps them to the response list of import models
        /// </summary>
        /// <param name="importResponse">The response to add the jobs to</param>
        /// <remarks>
        /// If there are errors then these are added to the response alerts
        /// </remarks>
        public async Task FetchAndMapJobs(DataResponse<CompositeImportModel> importResponse, CancellationToken cancellationToken = default)
        {
            var atsResponse = await smartPostingService.GetAllPostingsWithDetails(cancellationToken);

            if (atsResponse.HasData)
            {
                await hubClientService.SendInfoAlertAsync("Mapping SmartRecruiters jobs...", cancellationToken);
                var models = await Task.WhenAll(atsResponse.Data.Select(j => CreateImportModelFromAsync(j, importResponse, cancellationToken)));
                importResponse.Data?.AddRange(models.WhereNotNull());
            }
            else
            {
                await hubClientService.SendErrorAlertAsync("Error fetching jobs from SmartRecruiters....", cancellationToken: cancellationToken);
                importResponse.Alerts.AddRange(atsResponse.Alerts);
            }
        }

        /// <summary>
        /// Creates an individual standard import model from the SmartRecruiters job by mapping the fields
        /// </summary>
        /// <param name="j">The SmartRecruiters job</param>
        /// <param name="response">The response to add any alerts to</param>
        /// <returns></returns>
        private async Task <CompositeImportModel?> CreateImportModelFromAsync(PostingDetail j, DataResponse<CompositeImportModel> response, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return new CompositeImportModel()
                {
                    AtsName = "SmartRecruiters",
                    ApplicationUrl = j.ApplyUrl,
                    ContractType = j.TypeOfEmployment?.Label,
                    Description = j.JobAd?.Sections != null ? string.Format("<h3>{0}</h3>{1}", j.JobAd?.Sections?.JobDescription?.Title, j.JobAd?.Sections?.JobDescription?.Text ?? string.Empty) : string.Empty,
                    DisplayDate = j.ReleasedDate,
                    Identifier = j.Identifier,
                    Reference = j.RefNumber,
                    Title = j.Title,
                    Teams = [j.Department?.Label ?? j.Industry?.Label ?? j.Function?.Label ?? string.Empty],
                    Locations = [new() { Identifier = j.Name ?? j.Location?.City ?? string.Empty, City = j.Location?.City, Country = j.Location?.Country, Region = j.Location?.Region }],
                    Remote = j.Location != null && j.Location.Remote
                };
            }
            catch (Exception ex)
            {
                var alert = new AlertModel(AlertType.Danger, $"Error creating SmartRecruiters job {j.Title} ({j.Identifier}) - {ex.Message} - it will be skipped.");
                logger.LogError(ex, alert.Message);
                response.Alerts.Add(alert);
                await hubClientService.SendAlertAsync(alert, cancellationToken);
                return null;
            }
        }
    }
}
