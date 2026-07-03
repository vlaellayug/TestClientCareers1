using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Greenhouse.Models;
using Ph.BasePackage.Models;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Service for pulling in all job data from multiple external data sources
    /// </summary>
    public sealed class JobDataService
    {
        private readonly IGreenhouseJobBoardService jobBoardService;
        private readonly HarvestService? harvestService;
        private readonly ILogger<JobDataService> logger;
        private readonly HarvestConfig harvestConfig;
        private readonly IImportHubClientService hubClientService;
        private readonly GreenhouseConfig greenhouseConfig;

        /// <summary>
        /// Initializes a new instance of the <see cref="JobDataService"/> class
        /// </summary>
        /// <param name="logger">The logging service</param>
        /// <param name="jobBoardService">The service to get jobs from the job board</param>
        /// <param name="harvestService">The optional service to get job posting dates from Harvest</param>
        public JobDataService(ILogger<JobDataService> logger, IGreenhouseJobBoardService jobBoardService, IOptions<HarvestConfig> harvestConfig, IOptions<GreenhouseConfig> greenhouseConfig, 
            IImportHubClientService hubClientService, HarvestService? harvestService = null)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.jobBoardService = jobBoardService ?? throw new ArgumentNullException(nameof(jobBoardService));
            this.harvestConfig = harvestConfig.Value ?? throw new ArgumentNullException(nameof(harvestConfig));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.greenhouseConfig = greenhouseConfig.Value ?? throw new ArgumentNullException(nameof(greenhouseConfig));
            this.harvestService = harvestService;
        }

        /// <summary>
        /// Gets all job data from the external data sources
        /// </summary>
        /// <returns>A collection of jobs</returns>
        public async Task<DataResponse<GreenhouseJob>> GetAllJobs(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            DataResponse<GreenhouseJob> result = new();

            var jobBoardResponse = await jobBoardService.GetAllJobs(true, cancellationToken); // Gets the job posts from the Job Board API

            if (!jobBoardResponse.Success)
            {
                result.Alerts.Add(new AlertModel(AlertType.Danger, $"Error retrieving jobs from the Greenhouse Job Board API at {greenhouseConfig.ApiBaseUri}: " + jobBoardResponse.ToString()));
                return result;
            }
            else
            {
                await logger.LiveLogSuccessAsync(hubClientService, $"Retrieved jobs from the Greenhouse Job Board API at {jobBoardResponse.RequestUrl}");
            }

            /* Check if we are to map offices */

            if (greenhouseConfig.MapOffices)
            {
                var officesResponse = await jobBoardService.GetAllLocations(cancellationToken);

                if (!officesResponse.Success)
                {
                    await logger.LiveLogWarningAsync(hubClientService, "Error retrieving offices from Greenhouse: " + officesResponse.ToString());
                }
                else
                {
                    await MapOfficesToJobs(jobBoardResponse.Model.Jobs, officesResponse.Model.Offices);
                }
            }

            /* If the Harvest service is set we can map the job posting date to the job otherwise we just use the update date */

            if (harvestService != null && harvestConfig.IsConfigured)
            {
                var harvestResponse = await harvestService.GetAllJobDates(cancellationToken); // Gets the job publish dates from the Harvest API

                if (!harvestResponse.Success)
                {
                    var alert = new AlertModel(AlertType.Danger, "Error retrieving job publish dates from the Harvest API: " + harvestResponse.ToString());
                    result.Alerts.Add(alert);
                    await logger.LiveLogAsync(hubClientService, alert);
                }
                else
                {
                    await logger.LiveLogSuccessAsync(hubClientService, $"Retrieved jobs from the Harvest API at {harvestResponse.RequestUrl}");

                    var mappingService = new JobDataMappingService(logger);
                    result.Data = mappingService.MapJobs(jobBoardResponse, harvestResponse).ToList();
                    return result;
                }
            }
            else
            {
                result.Data = jobBoardResponse.Model?.Jobs?.ToList();
                return result;
            }

            return result;
        }

        /// <summary>
        /// Retrieves detailed information for a specific job posting.
        /// </summary>
        /// <param name="id">The unique identifier of the job posting.</param>
        /// <param name="includeQuestions">A flag indicating whether to include associated application questions.</param>
        /// <param name="includePayTransparency">A flag indicating whether to include pay transparency information.</param>
        /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
        /// <returns>A <see cref="DatumResponse{GreenhouseJob}"/> containing the job details or error information.</returns>
        public async Task<DatumResponse<GreenhouseJob>> GetJob(string id, bool includeQuestions = false, bool includePayTransparency = false, CancellationToken cancellationToken = default)
        {
            // Call the underlying service to fetch the job details.
            // This delegates the actual data retrieval to another service, likely interacting with an external API.
            var response = await jobBoardService.GetJobDetail(id, includeQuestions, includePayTransparency, cancellationToken: cancellationToken);

            // Initialize the result object with the job model from the response.
            // This ensures that even if there's an error, we can still return a DatumResponse structure.
            DatumResponse<GreenhouseJob> result = new()
            {
                Model = response.Model
            };

            // Check if the job retrieval was successful.
            if (!response.Success)
            {
                // If not successful, add an alert to the result.
                // The alert type is set to Danger to indicate an error.
                // A descriptive error message is constructed, falling back to a generic message if the response doesn't provide one.
                result.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? $"Error retrieving job {id}"));
            }

            // Return the constructed result, which contains either the job data or an error alert.
            return result;
        }

        /// <summary>
        /// Retrieves the JSON representation of a job posting.
        /// </summary>
        /// <param name="id">The unique identifier of the job posting.</param>
        /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the job's JSON string, or an empty string if the job is not found or an error occurs.</returns>
        public async Task<string> GetJobJson(string id, CancellationToken cancellationToken = default)
        {
            // Call the underlying job board service to fetch job details, specifically requesting the JSON representation.
            var response = await jobBoardService.GetJobDetail(id, includeJson: true, cancellationToken: cancellationToken);

            // Check if the service call was successful.
            if (response.Success)
            {
                // If successful, return the JSON string. Use the null-coalescing operator to ensure an empty string is returned if the Json property is null, preventing potential NullReferenceExceptions.
                return response.Json ?? string.Empty;
            }
            else
            {
                // If the service call failed (e.g., job not found, network error), return an empty string to indicate no JSON data is available.
                return string.Empty;
            }
        }

        /// <summary>
        /// This rather complex method taks a list of jobs and offices and then tries to create OfficeLocation items by looking at the parent and child Ids of the office
        /// </summary>
        /// <param name="jobs">The jobs list</param>
        /// <param name="offices">The offices list</param>
        private async Task MapOfficesToJobs(IEnumerable<GreenhouseJob> jobs, IEnumerable<Office> offices)
        {
            if (jobs == null)
            {
                await logger.LiveLogWarningAsync(hubClientService, "Cannot map jobs to offices as the jobs collection is empty");
                return;
            }

            if (offices == null)
            {
                await logger.LiveLogWarningAsync(hubClientService, "Cannot map jobs to offices as the offices collection is empty");
                return;
            }

            foreach (var job in jobs)
            {
                if (job.Offices != null && job.Offices.Any())
                {
                    job.OfficeLocations = [];

                    foreach (var jobOffice in job.Offices)
                    {
                        var officeChain = GetOfficesRecursively(offices, jobOffice.Id);

                        var newOffice = new OfficeLocation()
                        {
                            Id = jobOffice.Id,
                            Name = officeChain.Count > 0 ? officeChain[0].Location ?? officeChain[0].Name : jobOffice.Location ?? jobOffice.Name
                        };

                        if (officeChain.Count == 3)
                        {
                            newOffice.City = officeChain[0].Name;
                            newOffice.Region = officeChain[1].Name;
                            newOffice.Country = officeChain[2].Name;
                        }
                        else if (officeChain.Count == 2)
                        {
                            newOffice.City = officeChain[0].Name;
                            newOffice.Region = officeChain[0].Name;
                            newOffice.Country = officeChain[1].Name;
                        }
                        else if (officeChain.Count == 1)
                        {
                            newOffice.City = officeChain[0].Name;
                            newOffice.Region = officeChain[0].Name;
                            newOffice.Country = officeChain[0].Name;
                        }

                        job.OfficeLocations.Add(newOffice);

                        if (jobOffice.ChildIds != null && jobOffice.ChildIds.Any())
                        {
                            // Some offices will have children so we need to also fetch these

                            foreach (var childId in jobOffice.ChildIds)
                            {
                                var childOffices = GetOfficesRecursively(offices, childId);

                                if (childOffices != null && childOffices.Count != 0)
                                {
                                    if (childOffices.Count == 3)
                                    {
                                        job.OfficeLocations.Add(new OfficeLocation()
                                        {
                                            Id = childOffices[0].Id,
                                            Country = newOffice.Country,
                                            Region = childOffices[1].Name,
                                            City = childOffices[0].Name,
                                            Name = childOffices[0].Name
                                        });
                                    }
                                    else
                                    {
                                        job.OfficeLocations.Add(new OfficeLocation()
                                        {
                                            Id = childOffices[0].Id,
                                            Country = newOffice.Country,
                                            City = childOffices[0].Name,
                                            Region = childOffices[0].Name,
                                            Name = childOffices[0].Name
                                        });
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Given an office ID it creates a list of Offices back to the parent
        /// </summary>
        /// <param name="offices">The list of all offices</param>
        /// <param name="officeId">The office ID to locate</param>
        /// <param name="locations">A list of offices that is built up recursively by checking the parent of each office until it hits the root office that has no parent</param>
        /// <param name="iterations">The max iterations to perform to avoid recursive hell</param>
        /// <returns>A list of offices, going back to the country root (so the last in the list will be the ultimate parent, which is probably the country)</returns>
        private static List<Office> GetOfficesRecursively(IEnumerable<Office> offices, long officeId, List<Office>? locations = null, int iterations = 0)
        {
            locations ??= [];

            var office = offices.FirstOrDefault(x => x.Id == officeId);

            if (office == null)
            {
                return locations;
            }

            locations.Add(office);

            if (office.ParentId.HasValue && iterations < 4)
            {
                GetOfficesRecursively(offices, office.ParentId.Value, locations, iterations++);
            }

            return locations;
        }
    }
}
