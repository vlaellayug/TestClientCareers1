using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services.Mocks
{
    /// <summary>
    /// Mock implementation of the IWorkdayApplicationService for testing purposes.
    /// </summary>
    public class MockWorkdayApplicationService : IWorkdayApplicationService
    {
        private readonly IApplicationRequestCreator applicationRequestCreator;

        public MockWorkdayApplicationService(IApplicationRequestCreator applicationRequestCreator)
        {
            this.applicationRequestCreator = applicationRequestCreator;
        }

        public async Task<string> GenerateCandidateRequestXmlAsync(CandidateApplicationData candidateApplicationData, string? languageCode = null, CancellationToken ct = default)
        {
            if (candidateApplicationData.ScreeningQuestionnaires != null && candidateApplicationData.ScreeningQuestionnaires.Count > 0)
            {
                // remove any questionnaires that have no answers
                candidateApplicationData.ScreeningQuestionnaires = candidateApplicationData.ScreeningQuestionnaires.Where(q => q.Answers != null && q.Answers.Count > 0).ToList();
            }

            var envelope = await this.applicationRequestCreator.GenerateSoapRequestAsync(candidateApplicationData, languageCode, ct);
            var xml = this.applicationRequestCreator.SerializeSoapEnvelopeAsXml(envelope);

            return xml;
        }

        public async Task<SoapResponse<PutCandidateResponse>> SubmitApplicationAsync(CandidateApplicationData app, string? languageCode = null, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            await Task.Delay(750, ct); // Simulate some processing delay

            var xmlRequest = await GenerateCandidateRequestXmlAsync(app, languageCode, ct);

            return GetSuccessResponse(xmlRequest);

            // Returns a simulated success response
            static SoapResponse<PutCandidateResponse> GetSuccessResponse(string xmlRequest)
            {
                return new SoapResponse<PutCandidateResponse>
                {
                    XmlTemplatePath = "",
                    Endpoint = new Uri("https://mock.workday.endpoint/submit"),
                    Data = new PutCandidateResponse
                    {
                        Candidate_Reference = new CandidateDataReference { ID = [new() { Type = "WID", Text = "48a3d5902e7d9011d36f0023e4860000" }, new() { Type = "Candidate_ID", Text = "CAND-2040" }] },
                        Candidate_Job_Application_Data = new CandidateJobApplicationData
                        {
                            Job_Application_Reference = new JobApplicationDataReference { ID = [new() { Type = "WID", Text = "48a3d5902e7d9011d36f1361012f0000" }, new() { Type = "Job_Application_ID", Text = "JOB_APPLICATION-17-722" }] },
                            Job_Requisition_Reference = new JobRequisitionDataReference { ID = [new() { Type = "WID", Text = "e1bcaf26d7664c1b973d6ab528c5c32f" }, new() { Type = "Job_Requisition_ID", Text = "R-00015" }] }
                        },
                        Version = "44.0-mock"
                    },
                    HasData = true,
                    StatusCode = System.Net.HttpStatusCode.OK,
                    XmlRequest = xmlRequest,
                    XmlResponse = "<?xml version='1.0' encoding='UTF-8'?>\r\n<env:Envelope xmlns:env=\"http://schemas.xmlsoap.org/soap/envelope/\">\r\n<env:Body>\r\n<wd:Put_Candidate_Response xmlns:wd=\"urn:com.workday/bsvc\" wd:version=\"v45.0\">\r\n<wd:Candidate_Reference>\r\n<wd:ID wd:type=\"WID\">48a3d5902e7d9011d36f0023e4860000</wd:ID>\r\n<wd:ID wd:type=\"Candidate_ID\">CAND-2040</wd:ID>\r\n</wd:Candidate_Reference>\r\n<wd:Candidate_Job_Application_Data>\r\n<wd:Job_Application_Reference>\r\n<wd:ID wd:type=\"WID\">48a3d5902e7d9011d36f1361012f0000</wd:ID>\r\n<wd:ID wd:type=\"Job_Application_ID\">JOB_APPLICATION-17-722</wd:ID>\r\n</wd:Job_Application_Reference>\r\n<wd:Job_Requisition_Reference>\r\n<wd:ID wd:type=\"WID\">e1bcaf26d7664c1b973d6ab528c5c32f</wd:ID>\r\n<wd:ID wd:type=\"Job_Requisition_ID\">R-00015</wd:ID>\r\n</wd:Job_Requisition_Reference>\r\n</wd:Candidate_Job_Application_Data>\r\n</wd:Put_Candidate_Response>\r\n</env:Body>\r\n</env:Envelope>"
                };
            }

            // returns a simulated error response
#pragma warning disable CS8321 // Local function is declared but never used
            static SoapResponse<PutCandidateResponse> GetErrorResponse(string xmlRequest)
            {
                return new SoapResponse<PutCandidateResponse>
                {
                    XmlTemplatePath = "",
                    Endpoint = new Uri("https://mock.workday.endpoint/submit"),
                    Data = new PutCandidateResponse
                    {
                        Candidate_Reference = new CandidateDataReference { ID = [new() { Type = "WID", Text = "48a3d5902e7d9011d36f0023e4860000" }, new() { Type = "Candidate_ID", Text = "CAND-2040" }] },
                        Candidate_Job_Application_Data = new CandidateJobApplicationData
                        {
                            Job_Application_Reference = new JobApplicationDataReference { ID = [new() { Type = "WID", Text = "48a3d5902e7d9011d36f1361012f0000" }, new() { Type = "Job_Application_ID", Text = "JOB_APPLICATION-17-722" }] },
                            Job_Requisition_Reference = new JobRequisitionDataReference { ID = [new() { Type = "WID", Text = "e1bcaf26d7664c1b973d6ab528c5c32f" }, new() { Type = "Job_Requisition_ID", Text = "R-00015" }] }
                        },
                        Version = "44.0-mock"
                    },
                    HasData = true,
                    StatusCode = System.Net.HttpStatusCode.BadRequest,
                    XmlRequest = xmlRequest,
                    XmlResponse = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n<SOAP-ENV:Envelope xmlns:SOAP-ENV=\"http://schemas.xmlsoap.org/soap/envelope/\">\r\n<SOAP-ENV:Body>\r\n<SOAP-ENV:Fault xmlns:SOAP-ENV=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:wd=\"urn:com.workday/bsvc\">\r\n<faultcode>SOAP-ENV:Client.validationError</faultcode>\r\n<faultstring>Validation error occurred. Enter a phone number in the valid format: The number isn't recognized. Verify the country phone code and number.</faultstring>\r\n<detail>\r\n<wd:Validation_Fault>\r\n<wd:Validation_Error>\r\n<wd:Message>Enter a phone number in the valid format: The number isn't recognized. Verify the country phone code and number.</wd:Message>\r\n<wd:Detail_Message>Parm Candidate Contact Data Restricted by Candidate Contact Data-Enter a phone number in the valid format: [PhoneValidationMessage]{+3}- on Candidate Contact Data</wd:Detail_Message>\r\n<wd:Xpath>/wd:Put_Candidate_Request[1]/wd:Candidate_Data[1]/wd:Contact_Data[1]</wd:Xpath>\r\n</wd:Validation_Error>\r\n<wd:Validation_Error>\r\n<wd:Message>Enter a valid format for Phone Number.</wd:Message>\r\n<wd:Detail_Message>Parm Candidate Contact Data Restricted by Candidate Contact Data-Enter a valid format for Phone Number.{+1}- on Candidate Contact Data</wd:Detail_Message>\r\n<wd:Xpath>/wd:Put_Candidate_Request[1]/wd:Candidate_Data[1]/wd:Contact_Data[1]</wd:Xpath>\r\n</wd:Validation_Error>\r\n</wd:Validation_Fault>\r\n</detail>\r\n</SOAP-ENV:Fault>\r\n</SOAP-ENV:Body>\r\n</SOAP-ENV:Envelope>",
                    Error = new SoapError()
                    {
                        Code = "400",
                        Fault = "Validation error occurred. Enter a phone number in the valid format: The number isn't recognized. Verify the country phone code and number.",
                        Message = "Enter a phone number in the valid format: The number isn't recognized. Verify the country phone code and number.",
                        Detail = "Parm Candidate Contact Data Restricted by Candidate Contact Data-Enter a phone number in the valid format: [PhoneValidationMessage]{+3}- on Candidate Contact Data"
                    }
                };
            }
#pragma warning restore CS8321 // Local function is declared but never used
        }

        public Task<CandidateApplicationStatus> CheckIfCandidateHasAppliedForJob(string candidateReference, string jobRequisitionId, string? languageCode = null, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (jobRequisitionId.Equals("R-00015", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(new CandidateApplicationStatus()
                {
                    HasApplied = true,
                    Application = new JobAppliedTo()
                    {
                        JobRequisitionId = jobRequisitionId,
                        ApplicationId = "JOB_APPLICATION-17-722",
                        ApplicationRef = "c4c2018d6c159010ecc42110b8c30001",
                        StageName = "REVIEW",
                        StageRef = "31350d72f899430fb446b410c1e368cd",
                        AppliedDate = DateTime.UtcNow.AddDays(-5),
                        JobRequisitionRef = "e1bcaf26d7664c1b973d6ab528c5c32f",
                    }
                });
            }
            else
            {
                return Task.FromResult(new CandidateApplicationStatus()
                {
                    HasApplied = false
                });
            }
        }
    }
}