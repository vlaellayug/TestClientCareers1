using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Ats.WorkdayDirect;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    /// <summary>
    /// Covers the ContractType lineage for this tenant: the posting's Employee Type
    /// (Job_Type_Reference / Employee_Type_ID) flows onto WorkdayJob.EmployeeType and is
    /// surfaced as AzureJob.ContractType. The requisition's Employee_Contract_Type is not
    /// used because it carries no data for this tenant.
    /// </summary>
    [TestClass]
    public sealed class WorkdayContractTypeMappingTests
    {
        [TestMethod]
        public async Task UpdateContentWithAsync_MapsEmployeeTypeDescription_ToContractType()
        {
            var mapper = CreateMapper();

            var job = CreateJob(employeeType: new WorkdayField("wid-employee-type", "Employee_Type_ID", "Regular"));
            var content = new AzureJob();

            await mapper.UpdateContentWithAsync(content, CreateGroup(job), []);

            Assert.AreEqual("Regular", content.ContractType);
        }

        [TestMethod]
        public async Task UpdateContentWithAsync_PrefersEnrichedDescriptor_OverRawEmployeeTypeId()
        {
            var mapper = CreateMapper();

            // Simulates JobService enrichment having upgraded Description to the lookup descriptor.
            var employeeType = new WorkdayField("wid-employee-type", "Employee_Type_ID", "Temporary")
            {
                Description = "Temporary (inactive)"
            };
            var job = CreateJob(employeeType: employeeType);
            var content = new AzureJob();

            await mapper.UpdateContentWithAsync(content, CreateGroup(job), []);

            Assert.AreEqual("Temporary (inactive)", content.ContractType);
        }

        [TestMethod]
        public async Task UpdateContentWithAsync_DoesNotUseContractTypeOrPositionReference_ForContractType()
        {
            var mapper = CreateMapper();

            var job = CreateJob(employeeType: null);
            // These must NOT leak into ContractType - they were the source of the P######## bug.
            job.PositionReference = new WorkdayField("wid-position", "Position_ID", "P10016958");
            job.ContractType = new WorkdayField("wid-contract", "Employee_Contract_Type_ID", "Permanent");

            var content = new AzureJob();
            await mapper.UpdateContentWithAsync(content, CreateGroup(job), []);

            Assert.IsNull(content.ContractType);
        }

        [TestMethod]
        public async Task UpdateContentWithAsync_MapsLocalizedEmployeeType_ToContractTypeLocalizedField()
        {
            var mapper = CreateMapper();

            var defaultJob = CreateJob(employeeType: new WorkdayField("wid-en", "Employee_Type_ID", "Regular"));
            var spanishJob = CreateJob(employeeType: new WorkdayField("wid-es", "Employee_Type_ID", "Fijo"));

            var group = new WorkdayJobGroup { Id = defaultJob.Id, Reference = defaultJob.Reference, Title = defaultJob.Title };
            group.Jobs["en"] = defaultJob;
            group.Jobs["es"] = spanishJob;

            var content = new AzureJob();
            await mapper.UpdateContentWithAsync(content, group, []);

            var localized = content.LocalizedFields
                .SingleOrDefault(f => f.Field == nameof(AzureJob.ContractType) && f.Culture == "es");

            Assert.IsNotNull(localized, "Expected a localized ContractType field for 'es'.");
            Assert.AreEqual("Fijo", localized.Value);
        }

        [TestMethod]
        public void ToWorkdayPosting_MapsJobTypeReference_FromEmployeeTypeId()
        {
            var posting = WorkdayTestData.CreatePostingWithEmployeeType("Temporary");

            var mapped = posting.ToWorkdayPosting();

            Assert.IsNotNull(mapped.JobTypeReference);
            Assert.AreEqual("Temporary", mapped.JobTypeReference.Value);
            Assert.AreEqual("Employee_Type_ID", mapped.JobTypeReference.Name);
        }

        private static WorkdayContentMapperService CreateMapper()
        {
            var urlGenerator = new Mock<IUrlGenerator<AzureJob>>();
            urlGenerator.Setup(x => x.GenerateUrls(It.IsAny<AzureJob>())).Returns([]);

            var validIdentifier = new Mock<IValidIdentifierService>();
            validIdentifier.Setup(x => x.EnsureValidIdentifier(It.IsAny<string>()))
                .Returns<string>(id => id);

            var htmlCleaner = new Mock<IHtmlCleaner>();
            htmlCleaner.Setup(x => x.CleanHtml(It.IsAny<string?>(), It.IsAny<HtmlCleanerOptions?>()))
                .Returns<string?, HtmlCleanerOptions?>((html, _) => html ?? string.Empty);

            return new WorkdayContentMapperService(
                urlGenerator.Object,
                validIdentifier.Object,
                htmlCleaner.Object,
                Options.Create(CreateConfig()));
        }

        private static WorkdayJob CreateJob(WorkdayField? employeeType)
        {
            return new WorkdayJob
            {
                Id = "wid-job",
                Reference = "R-001115",
                Title = "Software Engineer",
                Status = new WorkdayField("wid-status", "Job_Requisition_Status_ID", "Open"),
                Description = "<p>Description</p>",
                Summary = "Summary",
                EmployeeType = employeeType
            };
        }

        private static WorkdayJobGroup CreateGroup(WorkdayJob job)
        {
            var group = new WorkdayJobGroup { Id = job.Id, Reference = job.Reference, Title = job.Title };
            group.Jobs["en"] = job;
            return group;
        }

        private static WorkdayConfig CreateConfig()
        {
            return new WorkdayConfig
            {
                DefaultLanguageCode = "en",
                Auth = new WorkdayAuth { ClientId = "client", ClientSecret = "secret" },
                RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["en"] = "refresh" },
                Endpoints = new WorkdayEndpoints
                {
                    ServiceBase = new Uri("https://example.test/ccx/"),
                    Tenant = "tenant",
                    Soap = new SoapConfig(),
                    Rest = new RestConfig(),
                    Raas = new RaaSConfig()
                },
                Mapping = new WorkdayMapping(),
                Apply = new WorkdayApply(),
                LookupFilters = new WorkdayLookupFilters(),
                XmlTemplatesRootPath = "App_Plugins/Workday",
                JobPostingSiteId = "External"
            };
        }
    }
}
