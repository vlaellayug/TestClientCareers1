using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Services;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    [TestClass]
    public sealed class WorkdayLookupServiceTests
    {
        [TestMethod]
        public async Task GetPhoneTypesAsync_ExcludesConfiguredIdsBeforeCaching()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Phone_Device_Type_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("bad-id", "Phone_Device_Type_ID", "Desk", "Desk"),
                    CreateReference("good-id", "Phone_Device_Type_ID", "Mobile", "Mobile")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Phone_Device_Type_ID"] = new()
                        {
                            ExcludedIds = ["bad-id"]
                        }
                    }
                });

            var first = await service.GetPhoneTypesAsync("en-GB", TestContext.CancellationToken);
            var second = await service.GetPhoneTypesAsync("en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[] { new KeyValuePair<string, string>("good-id", "Mobile") },
                first);

            CollectionAssert.AreEqual(first, second);
            integrationsService.Verify(x => x.GetAllReferencesAsync("Phone_Device_Type_ID", 500, "en-GB", It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task GetPhoneTypesAsync_ExcludesConfiguredLabelsCaseInsensitively()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Phone_Device_Type_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("desk", "Phone_Device_Type_ID", "Desk", "Desk"),
                    CreateReference("mobile", "Phone_Device_Type_ID", "Mobile", "Mobile")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["phone_device_type_id"] = new()
                        {
                            ExcludedLabels = ["desk"]
                        }
                    }
                });

            var results = await service.GetPhoneTypesAsync("en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[] { new KeyValuePair<string, string>("mobile", "Mobile") },
                results);
        }

        [TestMethod]
        public async Task GetPhoneTypesAsync_LeavesUnconfiguredReferenceTypesUnchanged()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Phone_Device_Type_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("desk", "Phone_Device_Type_ID", "Desk", "Desk"),
                    CreateReference("mobile", "Phone_Device_Type_ID", "Mobile", "Mobile")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Applicant_Source_ID"] = new()
                        {
                            ExcludedIds = ["desk"]
                        }
                    }
                });

            var results = await service.GetPhoneTypesAsync("en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[]
                {
                    new KeyValuePair<string, string>("desk", "Desk"),
                    new KeyValuePair<string, string>("mobile", "Mobile")
                },
                results);
        }

        [TestMethod]
        public async Task GetEthnicTypesAsync_PreservesCountryAndInactiveFilteringAfterConfiguredExclusions()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Ethnicity_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("keep", "Ethnicity_ID", "White", "White (United Kingdom)"),
                    CreateReference("drop", "Ethnicity_ID", "Asian", "Asian (United Kingdom)"),
                    CreateReference("other", "Ethnicity_ID", "Latino", "Latino (United States)"),
                    CreateReference("inactive", "Ethnicity_ID", "Old", "Old (United Kingdom) (inactive)")
                ]);

            integrationsService
                .Setup(x => x.GetAllReferencesAsync("ISO_3166-1_Alpha-2_Code", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("GB", "ISO_3166-1_Alpha-2_Code", "GB", "United Kingdom")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Ethnicity_ID"] = new()
                        {
                            ExcludedIds = ["drop"]
                        }
                    }
                });

            var results = await service.GetEthnicTypesAsync("GB", "en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[] { new KeyValuePair<string, string>("keep", "White (United Kingdom)") },
                results);
        }

        [TestMethod]
        public async Task GetEthnicTypesAsync_ReusesRawCachedListAcrossDifferentCountryCodes()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Ethnicity_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("gb", "Ethnicity_ID", "White", "White (United Kingdom)"),
                    CreateReference("us", "Ethnicity_ID", "Latino", "Latino (United States)")
                ]);

            integrationsService
                .Setup(x => x.GetAllReferencesAsync("ISO_3166-1_Alpha-2_Code", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("GB", "ISO_3166-1_Alpha-2_Code", "GB", "United Kingdom"),
                    CreateReference("US", "ISO_3166-1_Alpha-2_Code", "US", "United States")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(integrationsService, memoryCache);

            var gbResults = await service.GetEthnicTypesAsync("GB", "en-GB", TestContext.CancellationToken);
            var usResults = await service.GetEthnicTypesAsync("US", "en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[] { new KeyValuePair<string, string>("gb", "White (United Kingdom)") },
                gbResults);

            CollectionAssert.AreEqual(
                new[] { new KeyValuePair<string, string>("us", "Latino (United States)") },
                usResults);

            integrationsService.Verify(x => x.GetAllReferencesAsync("Ethnicity_ID", 500, "en-GB", It.IsAny<CancellationToken>()), Times.Once);
            integrationsService.Verify(x => x.GetAllReferencesAsync("ISO_3166-1_Alpha-2_Code", 500, "en-GB", It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task GetApplicantSourcesAsync_AllowedIdsRestrictsResultsToAllowlist()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Applicant_Source_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("LinkedIn", "Applicant_Source_ID", "LinkedIn", "LinkedIn"),
                    CreateReference("Indeed-Organic", "Applicant_Source_ID", "Indeed-Organic", "Indeed"),
                    CreateReference("Agency", "Applicant_Source_ID", "Agency", "Agency")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Applicant_Source_ID"] = new()
                        {
                            AllowedIds = ["LinkedIn", "Indeed-Organic"]
                        }
                    }
                });

            var results = await service.GetApplicantSourcesAsync("en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[]
                {
                    new KeyValuePair<string, string>("Indeed-Organic", "Indeed"),
                    new KeyValuePair<string, string>("LinkedIn", "LinkedIn")
                },
                results);
        }

        [TestMethod]
        public async Task GetApplicantSourcesAsync_AllowedIdsAppliedAfterExclusions()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Applicant_Source_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("LinkedIn", "Applicant_Source_ID", "LinkedIn", "LinkedIn"),
                    CreateReference("Indeed-Organic", "Applicant_Source_ID", "Indeed-Organic", "Indeed"),
                    CreateReference("Monster", "Applicant_Source_ID", "Monster", "Monster")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Applicant_Source_ID"] = new()
                        {
                            ExcludedIds = ["Indeed-Organic"],
                            AllowedIds = ["LinkedIn", "Indeed-Organic", "Monster"]
                        }
                    }
                });

            var results = await service.GetApplicantSourcesAsync("en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[]
                {
                    new KeyValuePair<string, string>("LinkedIn", "LinkedIn"),
                    new KeyValuePair<string, string>("Monster", "Monster")
                },
                results);
        }

        [TestMethod]
        public async Task GetApplicantSourcesAsync_AllowedIdsMatchReadableReferenceIdWhenKeyIsWid()
        {
            // Real Workday data emits an opaque WID as the key, but config uses the human-readable
            // reference id (e.g. "LinkedIn"). The allowlist must match against the readable id/DataId,
            // not only the emitted WID key, otherwise the list is filtered down to nothing.
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Applicant_Source_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("514bb18f9ff501a8a59c679da54e540d", "Applicant_Source_ID", "LinkedIn", "LinkedIn"),
                    CreateReference("78e2df1130ed1001673d7e81857b0002", "Applicant_Source_ID", "Bing", "Bing"),
                    CreateReference("514bb18f9ff501e6a917769da54e570d", "Applicant_Source_ID", "Agency", "Agency")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Applicant_Source_ID"] = new()
                        {
                            AllowedIds = ["LinkedIn", "Bing"]
                        }
                    }
                });

            var results = await service.GetApplicantSourcesAsync("en-GB", TestContext.CancellationToken);

            // Keys remain the WIDs (unchanged submission value), but filtering matched the readable ids.
            CollectionAssert.AreEqual(
                new[]
                {
                    new KeyValuePair<string, string>("78e2df1130ed1001673d7e81857b0002", "Bing"),
                    new KeyValuePair<string, string>("514bb18f9ff501a8a59c679da54e540d", "LinkedIn")
                },
                results);
        }

        [TestMethod]
        public async Task GetApplicantSourcesAsync_EmptyAllowedIdsReturnsAll()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Applicant_Source_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("LinkedIn", "Applicant_Source_ID", "LinkedIn", "LinkedIn"),
                    CreateReference("Indeed-Organic", "Applicant_Source_ID", "Indeed-Organic", "Indeed")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(
                integrationsService,
                memoryCache,
                new WorkdayLookupFilters
                {
                    ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Applicant_Source_ID"] = new()
                        {
                            AllowedIds = []
                        }
                    }
                });

            var results = await service.GetApplicantSourcesAsync("en-GB", TestContext.CancellationToken);

            Assert.AreEqual(2, results.Count);
        }

        [TestMethod]
        public async Task GetCountryPhoneCodesForCountryAsync_FiltersToMatchingCountryByName()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Country_Phone_Code_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("gb-wid", "Country_Phone_Code_ID", "44", "United Kingdom (+44)"),
                    CreateReference("us-wid", "Country_Phone_Code_ID", "1", "United States (+1)")
                ]);

            integrationsService
                .Setup(x => x.GetAllReferencesAsync("ISO_3166-1_Alpha-3_Code", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("GBR", "ISO_3166-1_Alpha-3_Code", "GBR", "United Kingdom"),
                    CreateReference("USA", "ISO_3166-1_Alpha-3_Code", "USA", "United States")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(integrationsService, memoryCache);

            var results = await service.GetCountryPhoneCodesForCountryAsync("GBR", "en-GB", TestContext.CancellationToken);

            CollectionAssert.AreEqual(
                new[] { new KeyValuePair<string, string>("gb-wid", "United Kingdom (+44)") },
                results);
        }

        [TestMethod]
        public async Task GetCountryPhoneCodesForCountryAsync_ReturnsEmptyForUnknownCountryCode()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Country_Phone_Code_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("gb-wid", "Country_Phone_Code_ID", "44", "United Kingdom (+44)")
                ]);

            integrationsService
                .Setup(x => x.GetAllReferencesAsync("ISO_3166-1_Alpha-3_Code", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("GBR", "ISO_3166-1_Alpha-3_Code", "GBR", "United Kingdom")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(integrationsService, memoryCache);

            var results = await service.GetCountryPhoneCodesForCountryAsync("ZZZ", "en-GB", TestContext.CancellationToken);

            Assert.AreEqual(0, results.Count);
        }

        [TestMethod]
        public async Task GetCountryPhoneCodesForCountryAsync_ReturnsAllWhenCountryCodeMissing()
        {
            var integrationsService = new Mock<IWorkdayIntegrationsService>(MockBehavior.Strict);
            integrationsService
                .Setup(x => x.GetAllReferencesAsync("Country_Phone_Code_ID", 500, "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateReference("gb-wid", "Country_Phone_Code_ID", "44", "United Kingdom (+44)"),
                    CreateReference("us-wid", "Country_Phone_Code_ID", "1", "United States (+1)")
                ]);

            using var memoryCache = new MemoryCache(new MemoryCacheOptions());
            var service = CreateService(integrationsService, memoryCache);

            var results = await service.GetCountryPhoneCodesForCountryAsync(string.Empty, "en-GB", TestContext.CancellationToken);

            Assert.AreEqual(2, results.Count);
        }

        private static WorkdayLookupService CreateService(
            Mock<IWorkdayIntegrationsService> integrationsService,
            IMemoryCache memoryCache,
            WorkdayLookupFilters? lookupFilters = null)
        {
            return new WorkdayLookupService(
                integrationsService.Object,
                memoryCache,
                Options.Create(new WorkdayConfig
                {
                    DefaultLanguageCode = "en",
                    Auth = new WorkdayAuth
                    {
                        ClientId = "client",
                        ClientSecret = "secret"
                    },
                    RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["en"] = "refresh"
                    },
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
                    LookupFilters = lookupFilters ?? new WorkdayLookupFilters(),
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External"
                }));
        }

        private static WorkdayReference CreateReference(string wid, string name, string value, string descriptor)
        {
            return new WorkdayReference
            {
                Reference = new WorkdayField(wid, name, value),
                Name = name,
                DataId = wid,
                DataType = "Text",
                DataDescriptor = descriptor
            };
        }

        public TestContext TestContext { get; set; }
    }
}
