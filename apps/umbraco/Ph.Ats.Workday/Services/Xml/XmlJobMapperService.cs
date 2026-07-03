using Microsoft.Extensions.Logging;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Models.Xml;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Workday.Services.Xml
{
    /// <summary>
    /// Used for converting an XML Workday report entry into a model we can pass to the import
    /// </summary>
    public sealed class XmlJobMapperService : ReportMapperBase<Report_DataReport_Entry>
    {
        private readonly ILogger<XmlJobMapperService> logger;

        public XmlJobMapperService(ILogger<XmlJobMapperService> logger, IImportHubClientService hubClientService) : base(hubClientService)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Converts the passed Workday report entry item to a Workday Import Model
        /// </summary>
        /// <param name="entry">The report entry</param>
        /// <returns>The converted model</returns>
        public override async Task<WorkdayImportModel?> ConvertToJobImportModelAsync(Report_DataReport_Entry entry, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var model = new WorkdayImportModel()
                {
                    Reference = entry.Job_Req_ID,
                    Title = entry.Job_Title?.Trim() ?? "[No Title]",
                    Description = entry.Job_Description,
                    JobFamilyGroup = entry.Job_Family?.Descriptor,
                    DisplayDate = await EnsureValidDateRangeAsync(entry.Job_Publish_Date, DateTime.Now, nameof(entry.Job_Publish_Date), entry.Job_Req_ID, cancellationToken),
                    PayType = entry.Pay_Type,
                    JobType = entry.Job_Type?.Descriptor,
                    ContractType = entry.Contract_Type,
                    ApplicationUrl = entry.Job_Url,
                    LanguageName = entry.Language?.Descriptor,
                    LanguageCode = entry.Language?.ID?.FirstOrDefault(x => x.type == "User_Language_ID")?.Value,
                    Locations = await ToLocationsAsync(entry, cancellationToken)
                };

                if (string.IsNullOrEmpty(model.JobFamilyGroup))
                {
                    await hubClientService.SendWarningAlertAsync($"The job {entry.Job_Req_ID} doesn't have a Job Family Group", cancellationToken);
                }

                return model;
            }
            catch (Exception ex)
            {
                if (logger != null && entry != null)
                {
                    logger.LogError(ex, "Error creating JobImportModel from Workday job {Job_Req_ID}: {Job_Title}", entry.Job_Req_ID, entry.Job_Title);
                    await hubClientService.SendErrorAlertAsync($"Error creating JobImportModel from {entry.Job_Req_ID} - {entry.Job_Title}: {ex.Message}", ex, cancellationToken);
                }

                return null;
            }
        }

        /// <summary>
        /// Converts the report entry locations to a nicer array of location models
        /// </summary>
        /// <param name="entry">The report entry</param>
        /// <returns>A list of Workday Locations</returns>
        private async Task<List<WorkdayLocation>> ToLocationsAsync(Report_DataReport_Entry entry, CancellationToken cancellationToken)
        {
            if (entry.Location_Address == null)
            {
                await hubClientService.SendWarningAlertAsync($"Job {entry.Job_Req_ID} ({entry.Job_Title}) had no locations value", cancellationToken);
                return [];
            }

            var locations = new List<WorkdayLocation>(entry.Location_Address.Length);

            foreach (var loc in entry.Location_Address)
            {
                locations.Add(new WorkdayLocation()
                {
                    City = !string.IsNullOrEmpty(loc.City) ? loc.City : loc.Region,
                    Country = loc.Country,
                    Name = loc.Location?.Descriptor ?? loc.City ?? loc.Region,
                    Region = loc.Region
                });
            }

            return locations;
        }
    }
}
