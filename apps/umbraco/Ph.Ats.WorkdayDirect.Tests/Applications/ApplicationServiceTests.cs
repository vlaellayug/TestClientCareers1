using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Models.Test;
using Ph.Ats.WorkdayDirect.Services;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Ats.WorkdayDirect.Soap.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    [TestClass]
    public class ApplicationServiceTests
    {
        private const string ValidCandidateId = "48a3d5902e7d9011d36f0023e4860000";

        [TestMethod]
        public async Task SubmitApplicationAsync_WithValidCandidateId_KeepsCandidateReference()
        {
            var application = ApplicationTestData.GetMockApplicationData(candidateId: ValidCandidateId);
            var recruitingService = new Mock<IWorkdayRecruitingService>();
            var requestCreator = new Mock<IApplicationRequestCreator>();
            var soapClient = new Mock<ISoapClient>();

            CandidateApplicationData? capturedRequest = null;

            recruitingService
                .Setup(x => x.GetCandidateDetailsByCandidateAsync(ValidCandidateId, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CandidateDetails
                {
                    CandidateId = ValidCandidateId,
                    EmailAddress = application.Candidate.EmailAddress,
                    FirstName = application.Candidate.FirstName,
                    LastName = application.Candidate.LastName
                });

            requestCreator
                .Setup(x => x.GenerateSoapRequestAsync(It.IsAny<CandidateApplicationData>(), null, It.IsAny<CancellationToken>()))
                .Callback<CandidateApplicationData, string?, CancellationToken>((app, _, _) => capturedRequest = app)
                .ReturnsAsync(new CandidateRequestSoapEnvelope());

            requestCreator
                .Setup(x => x.SerializeSoapEnvelopeAsXml(It.IsAny<CandidateRequestSoapEnvelope>()))
                .Returns("<xml />");

            soapClient
                .Setup(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateSuccessResponse());

            var service = CreateService(requestCreator, soapClient, recruitingService);

            var result = await service.SubmitApplicationAsync(application, ct: CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.IsNotNull(capturedRequest);
            Assert.AreEqual(ValidCandidateId, capturedRequest.Candidate.CandidateId);

            recruitingService.Verify(x => x.GetCandidateDetailsByCandidateAsync(ValidCandidateId, null, It.IsAny<CancellationToken>()), Times.Once);
            soapClient.Verify(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitApplicationAsync_WithInvalidFormatCandidateId_ClearsCandidateReferenceWithoutLookup()
        {
            var application = ApplicationTestData.GetMockApplicationData(candidateId: "not-a-wid");
            var recruitingService = new Mock<IWorkdayRecruitingService>(MockBehavior.Strict);
            var requestCreator = new Mock<IApplicationRequestCreator>();
            var soapClient = new Mock<ISoapClient>();

            CandidateApplicationData? capturedRequest = null;

            requestCreator
                .Setup(x => x.GenerateSoapRequestAsync(It.IsAny<CandidateApplicationData>(), null, It.IsAny<CancellationToken>()))
                .Callback<CandidateApplicationData, string?, CancellationToken>((app, _, _) => capturedRequest = app)
                .ReturnsAsync(new CandidateRequestSoapEnvelope());

            requestCreator
                .Setup(x => x.SerializeSoapEnvelopeAsXml(It.IsAny<CandidateRequestSoapEnvelope>()))
                .Returns("<xml />");

            soapClient
                .Setup(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateSuccessResponse());

            var service = CreateService(requestCreator, soapClient, recruitingService);

            var result = await service.SubmitApplicationAsync(application, ct: CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.IsNotNull(capturedRequest);
            Assert.IsNull(capturedRequest.Candidate.CandidateId);

            recruitingService.Verify(x => x.GetCandidateDetailsByCandidateAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
            soapClient.Verify(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitApplicationAsync_WhenCandidateIdLookupReturnsInvalidWidFault_ClearsCandidateReferenceAndContinues()
        {
            var application = ApplicationTestData.GetMockApplicationData(candidateId: ValidCandidateId);
            var recruitingService = new Mock<IWorkdayRecruitingService>();
            var requestCreator = new Mock<IApplicationRequestCreator>();
            var soapClient = new Mock<ISoapClient>();

            CandidateApplicationData? capturedRequest = null;

            recruitingService
                .Setup(x => x.GetCandidateDetailsByCandidateAsync(ValidCandidateId, null, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Error retrieving candidate by reference from Workday Recruiting: SOAP-ENV:Client.validationError: Validation error occurred. com.workday.exceptions.SerializationIdNotFoundException: Invalid ID value. '48a3d5902e7d9011d36f0023e4860000' is not a valid ID value for type = 'WID'"));

            requestCreator
                .Setup(x => x.GenerateSoapRequestAsync(It.IsAny<CandidateApplicationData>(), null, It.IsAny<CancellationToken>()))
                .Callback<CandidateApplicationData, string?, CancellationToken>((app, _, _) => capturedRequest = app)
                .ReturnsAsync(new CandidateRequestSoapEnvelope());

            requestCreator
                .Setup(x => x.SerializeSoapEnvelopeAsXml(It.IsAny<CandidateRequestSoapEnvelope>()))
                .Returns("<xml />");

            soapClient
                .Setup(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateSuccessResponse());

            var service = CreateService(requestCreator, soapClient, recruitingService);

            var result = await service.SubmitApplicationAsync(application, ct: CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.IsNotNull(capturedRequest);
            Assert.IsNull(capturedRequest.Candidate.CandidateId);

            recruitingService.Verify(x => x.GetCandidateDetailsByCandidateAsync(ValidCandidateId, null, It.IsAny<CancellationToken>()), Times.Once);
            soapClient.Verify(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitApplicationAsync_WithoutCandidateId_DoesNotPerformValidationLookup()
        {
            var application = ApplicationTestData.GetMockApplicationData();
            var recruitingService = new Mock<IWorkdayRecruitingService>(MockBehavior.Strict);
            var requestCreator = new Mock<IApplicationRequestCreator>();
            var soapClient = new Mock<ISoapClient>();

            CandidateApplicationData? capturedRequest = null;

            requestCreator
                .Setup(x => x.GenerateSoapRequestAsync(It.IsAny<CandidateApplicationData>(), null, It.IsAny<CancellationToken>()))
                .Callback<CandidateApplicationData, string?, CancellationToken>((app, _, _) => capturedRequest = app)
                .ReturnsAsync(new CandidateRequestSoapEnvelope());

            requestCreator
                .Setup(x => x.SerializeSoapEnvelopeAsXml(It.IsAny<CandidateRequestSoapEnvelope>()))
                .Returns("<xml />");

            soapClient
                .Setup(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateSuccessResponse());

            var service = CreateService(requestCreator, soapClient, recruitingService);

            var result = await service.SubmitApplicationAsync(application, ct: CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.IsNotNull(capturedRequest);
            Assert.IsNull(capturedRequest.Candidate.CandidateId);

            recruitingService.Verify(x => x.GetCandidateDetailsByCandidateAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
            soapClient.Verify(x => x.MakeRequestAsync<PutCandidateResponse>(ServiceType.Recruiting, "<xml />", null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SubmitApplicationAsync_WhenCandidateLookupFailsForOtherReasons_ThrowsAndSkipsSubmission()
        {
            var application = ApplicationTestData.GetMockApplicationData(candidateId: ValidCandidateId);
            var recruitingService = new Mock<IWorkdayRecruitingService>();
            var requestCreator = new Mock<IApplicationRequestCreator>(MockBehavior.Strict);
            var soapClient = new Mock<ISoapClient>(MockBehavior.Strict);

            recruitingService
                .Setup(x => x.GetCandidateDetailsByCandidateAsync(ValidCandidateId, null, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Error retrieving candidate by reference from Workday Recruiting: 503: Network or HTTP connection error."));

            var service = CreateService(requestCreator, soapClient, recruitingService);

            var ex = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.SubmitApplicationAsync(application, ct: CancellationToken.None));

            Assert.Contains("Network or HTTP connection error.", ex.Message);
            requestCreator.Verify(x => x.GenerateSoapRequestAsync(It.IsAny<CandidateApplicationData>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
            soapClient.Verify(x => x.MakeRequestAsync<PutCandidateResponse>(It.IsAny<ServiceType>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        private static ApplicationService CreateService(
            Mock<IApplicationRequestCreator> requestCreator,
            Mock<ISoapClient> soapClient,
            Mock<IWorkdayRecruitingService> recruitingService)
        {
            return new ApplicationService(
                Options.Create(new WorkdayConfig
                {
                    Auth = new WorkdayAuth
                    {
                        ClientId = "client",
                        ClientSecret = "secret"
                    },
                    RefreshTokens = new Dictionary<string, string> { ["en"] = "refresh" },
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
                    XmlTemplatesRootPath = "App_Plugins/Workday",
                    JobPostingSiteId = "External",
                    DefaultLanguageCode = "en"
                }),
                requestCreator.Object,
                soapClient.Object,
                recruitingService.Object,
                NullLogger<ApplicationService>.Instance);
        }

        private static SoapResponse<PutCandidateResponse> CreateSuccessResponse()
        {
            return new SoapResponse<PutCandidateResponse>
            {
                Endpoint = new Uri("https://example.test/workday"),
                XmlTemplatePath = string.Empty,
                StatusCode = System.Net.HttpStatusCode.OK,
                Data = new PutCandidateResponse
                {
                    Candidate_Reference = new CandidateDataReference
                    {
                        ID =
                        [
                            new() { Type = "WID", Text = ValidCandidateId },
                            new() { Type = "Candidate_ID", Text = "CAND-2040" }
                        ]
                    },
                    Candidate_Job_Application_Data = new CandidateJobApplicationData
                    {
                        Job_Application_Reference = new JobApplicationDataReference
                        {
                            ID =
                            [
                                new() { Type = "WID", Text = "48a3d5902e7d9011d36f1361012f0000" },
                                new() { Type = "Job_Application_ID", Text = "JOB_APPLICATION-17-722" }
                            ]
                        },
                        Job_Requisition_Reference = new JobRequisitionDataReference
                        {
                            ID =
                            [
                                new() { Type = "WID", Text = "e1bcaf26d7664c1b973d6ab528c5c32f" },
                                new() { Type = "Job_Requisition_ID", Text = "R-00015" }
                            ]
                        }
                    },
                    Version = "v45.0"
                }
            };
        }
    }
}
