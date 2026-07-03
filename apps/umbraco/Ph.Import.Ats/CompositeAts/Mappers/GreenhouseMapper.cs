using System.Web;
using Microsoft.Extensions.Logging;
using Ph.Ats.Greenhouse.Models;
using Ph.Ats.Greenhouse.Services;
using Ph.BasePackage.Models;
using Ph.Import.Ats.Greenhouse;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;

namespace Ph.Import.Ats.CompositeAts.Mappers
{
    /// <summary>
    /// Used to fetch and map jobs from Greenhouse for the Composite ATS import
    /// </summary>
    /// <remarks>This is just an example - it will need modifying</remarks>
    public class GreenhouseMapper
    {
        private readonly JobDataService greenhouseJobBoardService;
        private readonly ILocationMapperService locationMapperService;
        private readonly ILogger<GreenhouseMapper> logger;
        private readonly IImportHubClientService hubClientService;

        public GreenhouseMapper(JobDataService greenhouseJobBoardService, ILocationMapperService locationMapperService, ILogger<GreenhouseMapper> logger, IImportHubClientService hubClientService)
        {
            this.greenhouseJobBoardService = greenhouseJobBoardService;
            this.locationMapperService = locationMapperService;
            this.logger = logger;
            this.hubClientService = hubClientService;
        }

        /// <summary>
        /// Fetches the Greenhouse jobs from the ATS and then maps them to the response list of import models
        /// </summary>
        /// <param name="importResponse">The response to add the jobs to</param>
        /// <remarks>
        /// If there are errors then these are added to the response alerts
        /// </remarks>
        public async Task FetchAndMapJobs(DataResponse<CompositeImportModel> importResponse, CancellationToken cancellationToken = default)
        {
            var atsResponse = await greenhouseJobBoardService.GetAllJobs(cancellationToken);

            if (atsResponse.HasData)
            {
                await hubClientService.SendInfoAlertAsync("Mapping Greenhouse jobs...", cancellationToken);
                var models = await Task.WhenAll(atsResponse.Data.Select(j => CreateImportModelFromAsync(j, importResponse, cancellationToken)));
                importResponse.Data?.AddRange(models.WhereNotNull());
            }
            else
            {
                await hubClientService.SendErrorAlertAsync("Error fetching jobs from Greenhouse....", cancellationToken: cancellationToken);
                importResponse.Alerts.AddRange(atsResponse.Alerts);
            }
        }

        /// <summary>
        /// Creates an individual standard import model from the Greenhouse job by mapping the fields
        /// </summary>
        /// <param name="j">The Greenhouse job</param>
        /// <param name="response">The response to add any alerts to</param>
        /// <returns></returns>
        private async Task<CompositeImportModel?> CreateImportModelFromAsync(GreenhouseJob j, DataResponse<CompositeImportModel> response, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return new CompositeImportModel()
                {
                    AtsName = "GH",
                    ApplicationUrl = j.AbsoluteUrl,
                    Description = HttpUtility.HtmlDecode(j.Content),
                    DisplayDate = j.UpdatedDate,
                    Identifier = j.Identifier,
                    Reference = !string.IsNullOrEmpty(j.RequisitionId) ? j.RequisitionId : j.Id.ToString(),
                    Title = j.Title,
                    Remote = j.Metadata.GetRemoteStatus(),
                    Teams = j.Departments.Select(x => x.Name).ToList(),
                    ContractType = j.Metadata.GetEmploymentType(),
                    WorkType = j.Metadata.GetRemoteStatus() ? "Remote" : "On Premises",
                    Locations = j.OfficeLocations.Select(x => new AzureJobLocation() { Identifier = x.Name ?? j.Location?.Name ?? x.City, City = x.City, Region = x.Region, Country = x.Country }).ToList(),
                    Salary = MapFromCurrencyRange(j.Metadata.GetCurrencyRange())
                };
            }
            catch (Exception ex)
            {
                var alert = new AlertModel(AlertType.Danger, $"Error creating Greenhouse job {j.Title} ({j.Identifier}) - {ex.Message} - it will be skipped.");
                logger.LogError(ex, alert.Message);
                response.Alerts.Add(alert);
                await hubClientService.SendAlertAsync(alert, cancellationToken);
                return null;
            }
        }

        private static AzureJobSalary? MapFromCurrencyRange(CurrencyRange? currencyRange)
        {
            // guard
            if (currencyRange is null || (string.IsNullOrEmpty(currencyRange.MinValue) && string.IsNullOrEmpty(currencyRange.MaxValue)))
            {
                return null;
            }

            _ = double.TryParse(currencyRange.MinValue, out var min);
            _ = double.TryParse(currencyRange.MaxValue, out var max);

            // This check correctly handles both parse failures and actual zero values, as per the original logic.
            if (min == 0 && max == 0)
            {
                return null;
            }

            var description = currencyRange.MinValue != "0.0"
                ? $"${currencyRange.MinValue} - {currencyRange.MaxValue} per year"
                : $"${currencyRange.MaxValue} per year";

            return new AzureJobSalary
            {
                Currency = currencyRange.Unit ?? "USD",
                MaxValue = max,
                MinValue = min,
                Period = "annual",
                Description = description
            };
        }
    }
}
