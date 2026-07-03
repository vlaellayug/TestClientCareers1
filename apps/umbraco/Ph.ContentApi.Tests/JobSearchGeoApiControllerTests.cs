using Azure.Search.Documents;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Spatial;
using Moq;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Services;
using Ph.ContentApi.Controllers.JobBoard;
using Ph.ContentApi.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public sealed class JobSearchGeoApiControllerTests
    {
        private Mock<IAzureSearchService> azureSearchService = null!;
        private JobSearchApiController controller = null!;

        [TestInitialize]
        public void Setup()
        {
            azureSearchService = new Mock<IAzureSearchService>();
            controller = CreateController(azureSearchService.Object);
        }

        [TestCleanup]
        public void Cleanup() => controller.Dispose();

        // -------------------------------------------------------------------------
        // Happy path
        // -------------------------------------------------------------------------

        [TestMethod]
        public async Task GetAllJobsGeo_ReturnsOkWithMappedJobs_WhenJobsExist()
        {
            var jobs = new List<AzureJobResult>
            {
                BuildJob("job-1", "Software Engineer"),
                BuildJob("job-2", "Product Manager")
            };

            SetupGetAllJobs(jobs);

            var result = await controller.GetAllJobsGeo();

            var ok = result as OkObjectResult;
            ok.Should().NotBeNull();
            var response = ok!.Value as AllJobsGeoResponse;
            response.Should().NotBeNull();
            response!.TotalCount.Should().Be(2);
            response.Jobs.Should().HaveCount(2);
            response.Jobs[0].Id.Should().Be("job-1");
            response.Jobs[0].Title.Should().Be("Software Engineer");
            response.Jobs[1].Id.Should().Be("job-2");
        }

        [TestMethod]
        public async Task GetAllJobsGeo_ReturnsOkWithZeroCount_WhenIndexIsEmpty()
        {
            SetupGetAllJobs([]);

            var result = await controller.GetAllJobsGeo();

            var ok = result as OkObjectResult;
            ok.Should().NotBeNull();
            var response = ok!.Value as AllJobsGeoResponse;
            response.Should().NotBeNull();
            response!.TotalCount.Should().Be(0);
            response.Jobs.Should().BeEmpty();
        }

        // -------------------------------------------------------------------------
        // URL handling — regression: map uses job.Urls[] to pick locale URL,
        // not a single pre-resolved string
        // -------------------------------------------------------------------------

        [TestMethod]
        public async Task GetAllJobsGeo_PreservesAllUrls_NotJustDefaultUrl()
        {
            var job = BuildJob("job-1", "Engineer");
            job.Urls =
            [
                new AzureJobUrl { Culture = "en-US", Url = "/en/jobs/job-1/engineer/", IsDefault = true },
                new AzureJobUrl { Culture = "fr-FR", Url = "/fr/emplois/job-1/ingenieur/" }
            ];

            SetupGetAllJobs([job]);

            var result = await controller.GetAllJobsGeo();

            var response = ((OkObjectResult)result).Value as AllJobsGeoResponse;
            var item = response!.Jobs.Single();
            item.Urls.Should().HaveCount(2);
            item.Urls.Should().Contain(u => u.Culture == "en-US" && u.IsDefault);
            item.Urls.Should().Contain(u => u.Culture == "fr-FR");
        }

        // -------------------------------------------------------------------------
        // Location details — lat/lng propagation
        // -------------------------------------------------------------------------

        [TestMethod]
        public async Task GetAllJobsGeo_EmitsGeoJsonPoint_WhenLocationPointIsSet()
        {
            var job = BuildJob("job-1", "Engineer");
            job.Locations =
            [
                new AzureJobLocation
                {
                    Identifier = "London",
                    City = "London",
                    Country = "United Kingdom",
                    LocationPoint = GeographyPoint.Create(51.5074, -0.1278)
                }
            ];

            SetupGetAllJobs([job]);

            var result = await controller.GetAllJobsGeo();

            var response = ((OkObjectResult)result).Value as AllJobsGeoResponse;
            var locationDetail = response!.Jobs.Single().LocationDetails.Single();
            locationDetail.Identifier.Should().Be("London");
            // GeoJSON: coordinates[0] = longitude, coordinates[1] = latitude
            locationDetail.LocationPoint.Should().NotBeNull();
            locationDetail.LocationPoint!.Coordinates[0].Should().BeApproximately(-0.1278, 0.0001, "longitude is first in GeoJSON");
            locationDetail.LocationPoint.Coordinates[1].Should().BeApproximately(51.5074, 0.0001, "latitude is second in GeoJSON");
        }

        [TestMethod]
        public async Task GetAllJobsGeo_LocationPointIsNull_WhenLocationPointIsNotSet()
        {
            var job = BuildJob("job-1", "Engineer");
            job.Locations = [new AzureJobLocation { Identifier = "Remote", City = "Remote" }];

            SetupGetAllJobs([job]);

            var result = await controller.GetAllJobsGeo();

            var response = ((OkObjectResult)result).Value as AllJobsGeoResponse;
            var locationDetail = response!.Jobs.Single().LocationDetails.Single();
            locationDetail.LocationPoint.Should().BeNull();
        }

        // -------------------------------------------------------------------------
        // Azure Search options — field projection and caching
        // -------------------------------------------------------------------------

        [TestMethod]
        public async Task GetAllJobsGeo_RequestsCorrectFieldProjection()
        {
            SearchOptions? capturedOptions = null;

            azureSearchService
                .Setup(x => x.GetAllJobsAsync<AzureJobResult>(
                    It.IsAny<SearchOptions>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .Callback<SearchOptions, int?, CancellationToken>((opts, _, _) =>
                {
                    capturedOptions = opts;
                })
                .ReturnsAsync([]);

            await controller.GetAllJobsGeo();

            capturedOptions.Should().NotBeNull();
            capturedOptions!.Select.Should().BeEquivalentTo(
                new[] { "Id", "Title", "Urls", "Teams", "Locations", "DisplayDate" },
                because: "only the fields needed for map rendering should be fetched");
        }

        // -------------------------------------------------------------------------
        // Error handling
        // -------------------------------------------------------------------------

        [TestMethod]
        public async Task GetAllJobsGeo_Returns500_WhenAzureSearchThrows()
        {
            azureSearchService
                .Setup(x => x.GetAllJobsAsync<AzureJobResult>(
                    It.IsAny<SearchOptions>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Azure Search unavailable"));

            var result = await controller.GetAllJobsGeo();

            var statusResult = result as ObjectResult;
            statusResult.Should().NotBeNull();
            statusResult!.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        }

        [TestMethod]
        public async Task GetAllJobsGeo_Returns500_WhenCircuitIsOpen()
        {
            azureSearchService
                .Setup(x => x.GetAllJobsAsync<AzureJobResult>(
                    It.IsAny<SearchOptions>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AzureSearchResilienceService.TransientSearchUnavailableException("Circuit is open"));

            var result = await controller.GetAllJobsGeo();

            var statusResult = result as ObjectResult;
            statusResult.Should().NotBeNull();
            statusResult!.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        }

        // -------------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------------

        private void SetupGetAllJobs(List<AzureJobResult> jobs)
        {
            azureSearchService
                .Setup(x => x.GetAllJobsAsync<AzureJobResult>(
                    It.IsAny<SearchOptions>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(jobs);
        }

        private static AzureJobResult BuildJob(string id, string title)
        {
            return new AzureJobResult
            {
                Id = id,
                Title = title,
                DisplayDate = new DateTime(2025, 1, 15),
                Urls = [new AzureJobUrl { Culture = "en-US", Url = $"/en/jobs/{id}/", IsDefault = true }],
                Teams = [new AzureJobTeam { Name = "Engineering" }],
                Locations = [new AzureJobLocation { Identifier = "London", City = "London", Country = "UK" }]
            };
        }

        private static JobSearchApiController CreateController(IAzureSearchService azureSearchService)
        {
            var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
            return new JobSearchApiController(
                accessor,
                Mock.Of<IContentJsonSerializationService>(),
                Mock.Of<IDefaultLanguageService>(),
                Mock.Of<IUmbracoContextFactory>(),
                Mock.Of<IPublishedRouter>(),
                Mock.Of<IJobSearchService<AzureJobResult>>(),
                Mock.Of<IJobBoardDataService>(),
                Mock.Of<IRelatedJobsService>(),
                Mock.Of<ICachedJobService>(),
                jobFacetService: null,
                Mock.Of<ISearchFilterBuilder>(),
                Mock.Of<IJobBoardSiteService>(),
                azureSearchService,
                Options.Create(new AzureSearchConfig()),
                Mock.Of<IJobResultLocalizer>(),
                Mock.Of<ILogger<JobSearchApiController>>(),
                Mock.Of<IPublicAccessService>(),
                Mock.Of<IPublishedUrlProvider>());
        }
    }
}
