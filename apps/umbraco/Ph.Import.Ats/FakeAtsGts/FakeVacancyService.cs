using System.Text.Json;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Extensions;
using Ph.Gts.Api.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Import.Ats.FakeAtsGts
{
    /// <summary>
    /// This is used to generate fake vacancies. Duh! Set the number below.
    /// </summary>
    public sealed class FakeVacancyService : IExternalDataService<FakeVacancy>, IJobJsonService, IAtsConfigService
    {
        private readonly IImportHubClientService hubClientService;
        private readonly FakeAtsConfig config;

        private const int SeedValue = 123456789;

        public FakeVacancyService(IImportHubClientService hubClientService, IOptions<FakeAtsConfig> options)
        {
            this.hubClientService = hubClientService;
            config = options.Value;
        }

        public bool SupportsJobJson => true;

        public string EndpointUrl => "https://www.example.com/fake-ats-endoint/api/";

        public string Username => "faker";

        public bool SupportsJobSearch => false;

        public Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default)
        {
            var vacancy = RandomVacancyGenerator.GetRandomVacancy(new Random(GetDeterministicSeed(id)), companyName: config.CompanyName);
            vacancy.Id = id;

            return Task.FromResult(JsonSerializer.Serialize(vacancy) ?? string.Empty);
        }

        /// <summary>
        /// Stable djb2-style hash of the id string, used to seed Random so the same id always produces the same vacancy.
        /// </summary>
        private static int GetDeterministicSeed(string id)
        {
            unchecked
            {
                int hash = 5381;
                foreach (char c in id)
                {
                    hash = hash * 33 ^ c;
                }
                return hash;
            }
        }

        public string GetConfigJson()
        {
            var configJson = new
            {
                VacanciesToCreate = config.NumberOfVacancies,
                Password = "a1b'@cdefghijklmonp!",
                SomeOtherValue = "This is test data"
            };

            return JsonSerializer.Serialize(configJson);
        }

        public async Task<DataResponse<FakeVacancy>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            DataResponse<FakeVacancy> response = new();

            var localSeed = new Random(SeedValue);

            await hubClientService.SendInfoAlertAsync($"Hold on, as we are about to generate {config.NumberOfVacancies} random fake vacancies...", cancellationToken);

            var vacancies = RandomVacancyGenerator.GetRandomVacancies(config.NumberOfVacancies, localSeed, config.CompanyName).ToList();

            vacancies.InsertRange(0, DemoVacancyGenerator.GetVacanciesForDemo(localSeed));

            if (config.Delay)
            {
                var delayPeriod = TimeSpan.FromSeconds(config.DelaySeconds);
                await hubClientService.SendWarningAlertAsync($"Introducing an artificial delay of {delayPeriod} to make things more realistic...!", cancellationToken);

                await Task.Delay(delayPeriod, cancellationToken);
            }

            response.Data = vacancies;

            return response;
        }

        public Task<string> SearchJobsAsync(string? id = null, string? reference = null, string? keyword = null)
        {
            throw new NotImplementedException();
        }

        Task<DataResponse<AtsJob>> IJobJsonService.SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// This maps our fake vacancies to the Azure vacancy model
    /// </summary>
    public class FakeJobContentMapperService : GtsContentMapperBase<Job, FakeVacancy>
    {
        private readonly IUrlGenerator<Job> jobUrlGenerator;
        private readonly GtsCompanyService companyService;

        public FakeJobContentMapperService(IUrlGenerator<Job> jobUrlGenerator, GtsCompanyService companyService, IValidIdentifierService validIdentifierService) : base(jobUrlGenerator, validIdentifierService)
        {
            this.jobUrlGenerator = jobUrlGenerator;
            this.companyService = companyService;
        }

        public override async Task UpdateContentWithAsync(Job job, FakeVacancy n, List<AlertModel> alerts)
        {
            var company = await companyService.GetDefaultCompanyAsync();

            job.CompanyAsCompanyName = company.CompanyName;

            job.Description = string.IsNullOrEmpty(n.AdditionalDescription)
                ? n.Description
                : n.Description + "\n" + n.AdditionalDescription;
            job.Department = n.Teams.FirstOrDefault()?.Name;
            job.PostingPublishTime = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(n.CreateDate);
            job.PostingRegion = n.WorkPattern != null && n.WorkPattern.Contains("remote", StringComparison.OrdinalIgnoreCase) ? PostingRegion.Telecommute : PostingRegion.Unspecified;

            job.Addresses.AddRange(n.Locations.Select(x => $"{x.City}, {x.Region}, {x.Country}"));

            if (n.Type.Contains("full", StringComparison.OrdinalIgnoreCase))
            {
                job.EmploymentTypes.Add(EmploymentType.FullTime);
            }
            else if (n.Type.Contains("part", StringComparison.OrdinalIgnoreCase))
            {
                job.EmploymentTypes.Add(EmploymentType.PartTime);
            }
            else if (n.Type.Contains("contract", StringComparison.OrdinalIgnoreCase))
            {
                job.EmploymentTypes.Add(EmploymentType.Contractor);
            }

            job.AddOrUpdateWorkPattern(n.WorkPattern);

            job.AddOrUpdateApplicationUrl(n.ApplicationUrl);

            job.AddOrUpdateTeams(n.Teams.Select(t => t.Name));

            if (n.Salary != null && n.Salary?.MaxValue > 0 && n.Salary?.MinValue > 0)
            {
                job.CompensationInfo = new CompensationInfo();

                job.CompensationInfo.Entries.Add(new CompensationInfo.Types.CompensationEntry()
                {
                    Range = new CompensationInfo.Types.CompensationRange()
                    {
                        MaxCompensation = new Google.Type.Money()
                        {
                            DecimalValue = (decimal)n.Salary.MaxValue.Value,
                            CurrencyCode = n.Salary.Currency
                        },
                        MinCompensation = new Google.Type.Money()
                        {
                            DecimalValue = (decimal)n.Salary.MinValue.Value,
                            CurrencyCode = n.Salary.Currency
                        }
                    },
                    Type = CompensationInfo.Types.CompensationType.Base,
                    Unit = CompensationInfo.Types.CompensationUnit.Yearly
                });
            }

            // Remember to call base class to generate Ids and URLs
            await base.UpdateContentWithAsync(job, n, alerts);
        }
    }

    /// <summary>
    /// This maps our fake vacancy primary key
    /// </summary>
    /// <remarks>
    /// Because each fake vacancy has a random GUID as it's ID they will always appear as new vacancies and so can never be updated
    /// </remarks>
    public class FakeJobManagementService : GtsManagementServiceBase<FakeVacancy>
    {
        public FakeJobManagementService(IDataRespositoryService<Job> dataRepositoryService, IContentMapperService<Job, FakeVacancy> contentMapperService, IExternalDataService<FakeVacancy> externalDataService,
            IOptions<ImportConfig> importConfig, ILogger<ManagementServiceBase<Job, FakeVacancy>> logger, IImportHubClientService hubClientService, IHashCodeGenerator hashCodeGenerator, ICacheManagementService<Job> cacheManagementService)
            : base(dataRepositoryService, contentMapperService, externalDataService, importConfig, logger, hubClientService, hashCodeGenerator, cacheManagementService)
        {
        }
    }

    /// <summary>
    /// Fake importer
    /// </summary>
    public class FakeJobImportService<N> : GtsImportService<N> where N : class, INewContent
    {
        public FakeJobImportService(IContentManagementService<Job, N> managementService, ILogger<ImportServiceBase<Job, N>> logger, ISiteMapXmlService<Job> siteMapXmlService, ILookupGenerationService<Job> lookupGenerationService,
            IDataRespositoryService<Job> dataRespositoryService, IOptions<ImportConfig> importConfig, IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches, IWebHostEnvironment webHostEnvironment,
            IOptionsMonitor<HostingSettings> hostingSettings, IEmailBuilder emailBuilder, ICacheManagementService<Job> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService)
            : base(managementService, logger, siteMapXmlService, lookupGenerationService, dataRespositoryService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
        {
        }
    }


    /// <summary>
    /// Faking lookups
    /// </summary>
    public class FakeLookupGenerationService : GtsLookupGenerationServiceBase
    {
        public FakeLookupGenerationService(IOptions<ImportConfig> importConfigOptions, ILogger<LookupGenerationServiceBase<Job>> logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, AppCaches appCaches)
            : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches)
        {
        }
    }
}
