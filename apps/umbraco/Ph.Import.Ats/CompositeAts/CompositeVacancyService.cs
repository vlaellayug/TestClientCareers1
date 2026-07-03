using Ph.BasePackage.Models;
using Ph.Import.Ats.CompositeAts.Mappers;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.CompositeAts
{
    /// <summary>
    /// Service responsible for getting new jobs from multiple ATS systems. These need to be injected in the constructor and registered in the Composer.
    /// </summary>
    /// <remarks>
    /// This is just a demo example with Workday, SR and Greenhouse. You need to configure the appSettings.json with credentials for all services used.
    /// You will then need to create a mapper for each service (see the Mappers folder) for examples.
    /// </remarks>
    public sealed class CompositeVacancyService : IExternalDataService<CompositeImportModel>
    {
        private readonly GreenhouseMapper greenhouseMapper;
        private readonly WorkdayMapper workdayMapper;
        private readonly SmartMapper smartMapper;

        public CompositeVacancyService(GreenhouseMapper greenhouseMapper, WorkdayMapper workdayMapper, SmartMapper smartMapper)
        {
            this.greenhouseMapper = greenhouseMapper;
            this.workdayMapper = workdayMapper;
            this.smartMapper = smartMapper;
        }

        /// <summary>
        /// Gets the new vacancies from the multiple ATS systems that are integrated
        /// </summary>
        /// <returns>A list of import models</returns>
        public async Task<DataResponse<CompositeImportModel>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = new DataResponse<CompositeImportModel>
            {
                Data = []
            };

            // Add each ATS mapper that maps the jobs from the ATS to the composite import model

            Task[] atsTasks =
            [
                greenhouseMapper.FetchAndMapJobs(response, cancellationToken),
                workdayMapper.FetchAndMapJobs(response, cancellationToken),
                smartMapper.FetchAndMapJobs(response, cancellationToken)
            ];

            try
            {
                await Task.WhenAll(atsTasks); // run them all in parallel
            }
            catch (Exception ex)
            {
                response.Alerts.Add(new AlertModel(AlertType.Warning, ex.Message));
            }

            return response;
        }
    }
}