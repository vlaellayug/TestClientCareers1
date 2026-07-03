using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.Import.Ats.SuccessFactors.EasyApply;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Tests
{
    [TestClass]
    public class SuccessFactorsDirectApplicationFormSourceTests
    {
        [TestMethod]
        public async Task GetFormSourceDataAsync_MapsJobAndScreeningPayload()
        {
            var service = new FakeJobService
            {
                JobResponse = new ResponseWrapper<SapODataSingleResponse<JobRequisition>>
                {
                    Success = true,
                    Model = new SapODataSingleResponse<JobRequisition>
                    {
                        Data = new JobRequisition
                        {
                            JobReqId = "3140",
                            JobCode = "REF-3140",
                            Country = "GB",
                            Deleted = "Not Deleted",
                            Status = "Open",
                            DefaultLanguage = "en_GB",
                            AppTemplateId = "242",
                            TemplateName = "Drivers",
                            JobReqLocales = new SapListWrapper<JobReqLocale>
                            {
                                Results =
                                [
                                    new JobReqLocale
                                    {
                                        JobReqLocalId = "1",
                                        Locale = "en_GB",
                                        JobTitle = "Driver"
                                    }
                                ]
                            },
                            Locations = new SapListWrapper<LocationObjWrapper>
                            {
                                Results =
                                [
                                    new LocationObjWrapper
                                    {
                                        Value = new SapListWrapper<Location>
                                        {
                                            Results =
                                            [
                                                new Location
                                                {
                                                    ExternalCode = "LON",
                                                    Name = "London",
                                                    Address = new LocationAddress
                                                    {
                                                        AddressId = "1",
                                                        City = "London",
                                                        State = "Greater London",
                                                        ZipCode = "SW1A 1AA",
                                                        CountryCode = "GB"
                                                    }
                                                }
                                            ]
                                        }
                                    }
                                ]
                            }
                        }
                    }
                },
                ScreeningResponse = new ResponseWrapper<JobScreeningResponse>
                {
                    Success = true,
                    Model = new JobScreeningResponse
                    {
                        Data = new JobScreeningRequisition
                        {
                            JobReqId = "3140",
                            Questions = new SapListWrapper<ScreeningQuestion>
                            {
                                Results =
                                [
                                    new ScreeningQuestion
                                    {
                                        QuestionId = "10",
                                        Order = "1",
                                        QuestionName = "Can you work weekends?",
                                        QuestionType = "QUESTION_MULTI_CHOICE",
                                        Required = true,
                                        Choices = new SapListWrapper<ScreeningChoice>
                                        {
                                            Results =
                                            [
                                                new ScreeningChoice { OptionId = "1", OptionLabel = "Yes" },
                                                new ScreeningChoice { OptionId = "2", OptionLabel = "No" }
                                            ]
                                        }
                                    }
                                ]
                            }
                        }
                    }
                }
            };

            var source = new SuccessFactorsDirectApplicationFormSource(service);

            var result = await source.GetFormSourceDataAsync(new ApplicationFormSourceRequest
            {
                JobId = "3140"
            }, TestContext.CancellationToken);

            Assert.AreEqual("3140", result.JobId);
            Assert.AreEqual("REF-3140", result.Reference);
            Assert.AreEqual("Driver", result.Title);
            Assert.AreEqual("en_GB", result.JobAttributes["defaultLanguage"]);
            Assert.AreEqual("JobAppTemplate_242", result.JobAttributes["templateEntityName"]);
            Assert.Contains("Can you work weekends?", result.RawQuestionnairePayload!);
        }

        public TestContext TestContext { get; set; } = null!;

        private sealed class FakeJobService : ISuccessFactorsApplicationJobService
        {
            public ResponseWrapper<SapODataSingleResponse<JobRequisition>> JobResponse { get; set; } = new();

            public ResponseWrapper<JobScreeningResponse> ScreeningResponse { get; set; } = new();

            public Task<ResponseWrapper<SapODataSingleResponse<JobRequisition>>> GetJobDetailAsync(string id, CancellationToken cancellationToken = default) =>
                Task.FromResult(JobResponse);

            public Task<ResponseWrapper<JobScreeningResponse>> GetJobScreeningQuestions(string id, CancellationToken cancellationToken = default) =>
                Task.FromResult(ScreeningResponse);
        }
    }
}
