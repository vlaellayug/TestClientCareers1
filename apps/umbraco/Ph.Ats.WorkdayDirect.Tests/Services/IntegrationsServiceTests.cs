using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Services;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;
using Ph.Ats.WorkdayDirect.Soap.Models.Integrations.GetReferencesResponse;
using Ph.SignalR.Hubs;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    [TestClass]
    public sealed class IntegrationsServiceTests
    {
        // The tenant's external career site only enables Reading/Speaking/Writing, but Get_References returns the
        // full global list including "Overall" and "Comprehension". Selecting a disabled value as the default ability
        // type causes Workday to reject Put_Candidate ("does not meet the restrictions defined for this field").
        private static readonly (string Id, string Descriptor)[] AbilityTypes =
        [
            ("Writing", "Writing"),
            ("Speaking", "Speaking"),
            ("Reading", "Reading"),
            ("Overall", "Overall"),
            ("Comprehension", "Comprehension")
        ];

        [TestMethod]
        public async Task GetDefaultLanguageAbilityTypeAsync_DoesNotResolveExcludedValue_EvenWhenConfiguredDefaultIsExcluded()
        {
            // Configure the default to the excluded "Overall" and exclude it (plus Comprehension) via LookupFilters.
            // Without filtering the resolver would match "Overall" exactly and send it, reproducing the rejection.
            var service = CreateService(
                defaultLanguageAbilityType: "Overall",
                exclusions: new WorkdayLookupExclusionRule { ExcludedIds = ["Overall", "Comprehension"] });

            // Distinct language code per test: the resolver caches results in a static dictionary keyed by
            // language code, so sharing a key would leak resolved values across tests in the same run.
            var result = await service.GetDefaultLanguageAbilityTypeAsync("test-excluded-default", TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreNotEqual("Overall", result.Reference.Value);
            Assert.AreNotEqual("Comprehension", result.Reference.Value);
        }

        [TestMethod]
        public async Task GetDefaultLanguageAbilityTypeAsync_FallbackToFirst_SkipsExcludedValues()
        {
            // "Overall" is first in the (unsorted) global list. With a default that matches nothing, the resolver
            // falls back to the first entry; the exclusion must remove "Overall" before that fallback runs.
            var service = CreateService(
                defaultLanguageAbilityType: "DoesNotExist",
                exclusions: new WorkdayLookupExclusionRule { ExcludedIds = ["Overall", "Comprehension"] },
                orderedIds: ["Overall", "Comprehension", "Writing", "Speaking", "Reading"]);

            var result = await service.GetDefaultLanguageAbilityTypeAsync("test-fallback-first", TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("Writing", result.Reference.Value);
        }

        [TestMethod]
        public async Task GetDefaultLanguageAbilityTypeAsync_ResolvesConfiguredValidValue()
        {
            var service = CreateService(
                defaultLanguageAbilityType: "Speaking",
                exclusions: new WorkdayLookupExclusionRule { ExcludedIds = ["Overall", "Comprehension"] });

            var result = await service.GetDefaultLanguageAbilityTypeAsync("test-valid-default", TestContext.CancellationToken);

            Assert.IsNotNull(result);
            Assert.AreEqual("Speaking", result.Reference.Value);
        }

        private static IntegrationsService CreateService(
            string defaultLanguageAbilityType,
            WorkdayLookupExclusionRule exclusions,
            string[]? orderedIds = null)
        {
            var soapClient = new Mock<ISoapClient>(MockBehavior.Strict);
            soapClient
                .Setup(x => x.MakeRequestAsync<Get_References_Response>(
                    It.IsAny<ServiceType>(),
                    It.IsAny<string>(),
                    It.IsAny<Dictionary<string, string>>(),
                    It.IsAny<string?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(BuildResponse(orderedIds));

            var hub = new Mock<IImportHubClientService>();
            var env = new Mock<IWebHostEnvironment>();
            env.SetupGet(x => x.EnvironmentName).Returns("Production");

            var config = Options.Create(BuildConfig(defaultLanguageAbilityType, exclusions));

            return new IntegrationsService(
                soapClient.Object,
                NullLogger<IntegrationChecksService>.Instance,
                config,
                hub.Object,
                env.Object);
        }

        private static SoapResponse<Get_References_Response> BuildResponse(string[]? orderedIds)
        {
            var lookup = AbilityTypes.ToDictionary(a => a.Id, a => a.Descriptor);
            var ids = orderedIds ?? AbilityTypes.Select(a => a.Id).ToArray();

            var referenceIds = ids.Select(id => new Reference_ID
            {
                Descriptor = "Language Ability Type",
                Reference_ID_Reference = new Reference_ID_Reference
                {
                    ID =
                    [
                        new ID { Type = "WID", Text = $"wid-{id}" },
                        new ID { Type = "Language_Ability_Type_ID", Text = id }
                    ]
                },
                Reference_ID_Data = new Reference_ID_Data
                {
                    ID = id,
                    Reference_ID_Type = "Language_Ability_Type_ID",
                    Referenced_Object_Descriptor = lookup[id]
                }
            }).ToList();

            var response = new Get_References_Response
            {
                Request_Criteria = new Request_Criteria { Reference_ID_Type = "Language_Ability_Type_ID" },
                Response_Filter = new Response_Filter { Page = 1, Count = 500 },
                Response_Results = new Response_Results { Total_Results = referenceIds.Count, Total_Pages = 1, Page_Results = referenceIds.Count, Page = 1 },
                Response_Data = new Response_Data { Reference_ID = referenceIds },
                Wd = "urn:com.workday/bsvc",
                Version = "v45.0"
            };

            return new SoapResponse<Get_References_Response>
            {
                XmlTemplatePath = "Get_References_Request.xml",
                Endpoint = new Uri("https://example.test/ccx/"),
                Data = response,
                HasData = true,
                StatusCode = HttpStatusCode.OK
            };
        }

        private static WorkdayConfig BuildConfig(string defaultLanguageAbilityType, WorkdayLookupExclusionRule exclusions)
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
                Apply = new WorkdayApply { DefaultLanguageAbilityType = defaultLanguageAbilityType },
                LookupFilters = new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Language_Ability_Type_ID"] = exclusions
                    }
                },
                XmlTemplatesRootPath = "App_Plugins/Workday",
                JobPostingSiteId = "External"
            };
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
