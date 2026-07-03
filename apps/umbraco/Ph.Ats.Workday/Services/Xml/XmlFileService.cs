using System.Xml.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Workday.Models;
using Ph.Ats.Workday.Models.Xml;
using Ph.BasePackage.Extensions;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Workday.Services.Xml
{
    /// <summary>
    /// Service that reads Workday XML report from disk.
    /// </summary>
    /// <remarks>
    /// This can be useful for testing as you can read from a dump of the XML on local filesystem
    /// </remarks>
    public sealed class XmlFileService : IWorkdayReportClient
    {
        private readonly ILogger<XmlFileService> logger;
        private readonly IImportHubClientService hubClientService;
        private readonly IOptions<WorkdayAtsConfig> workdayConfig;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly XmlJobMapperService reportJobMapperService;

        public XmlFileService(XmlJobMapperService reportJobMapperService, ILogger<XmlFileService> logger, IImportHubClientService hubClientService, IOptions<WorkdayAtsConfig> workdayConfig, IWebHostEnvironment webHostEnvironment)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.reportJobMapperService = reportJobMapperService ?? throw new ArgumentNullException(nameof(reportJobMapperService));
            this.workdayConfig = workdayConfig;
            this.webHostEnvironment = webHostEnvironment;
        }

        /// <summary>
        /// Gets the deserialised data
        /// </summary>
        /// <typeparam name="T">The type to deserialise to</typeparam>
        /// <param name="path">The full (absolute) file path to the XML</param>
        /// <returns>A wrapper containing the respose</returns>
        public async Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> GetJobData(CancellationToken cancellationToken)
        {
            var response = new ResponseWrapper<IEnumerable<WorkdayImportModel>>()
            {
                Success = false
            };

            var path = webHostEnvironment.MapPathPhDataRoot(workdayConfig.Value.TestXmlResponsePath);

            if (!File.Exists(path))
            {
                response.StatusCode = System.Net.HttpStatusCode.NotFound;
                response.StatusReason = "No file found at the path " + path;
            }
            else
            {
                try
                {
                    using (FileStream stream = File.OpenRead(path))
                    {
                        var serializer = new XmlSerializer(typeof(Report_Data));
                        var model = (Report_Data?)serializer.Deserialize(stream);

                        var entries = model?.Report_Entry;

                        if (entries != null && entries.Length > 0)
                        {
                            var mappedJobs = new List<WorkdayImportModel>(entries.Length);

                            foreach (var entry in entries)
                            {
                                var mappedJob = await reportJobMapperService.ConvertToJobImportModelAsync(entry, cancellationToken);

                                if (mappedJob != null)
                                {
                                    mappedJobs.Add(mappedJob);
                                }
                            }

                            response.Model = mappedJobs;
                        }
                        else
                        {
                            response.Model = [];
                        }

                        response.StatusCode = System.Net.HttpStatusCode.OK;
                        response.Success = true;
                    }
                }
                catch (InvalidOperationException ex)
                {
                    await logger.LiveLogErrorAsync(hubClientService, $"Error deserializing XML to {typeof(IEnumerable<WorkdayImportModel>)}", ex);

                    if (ex.InnerException != null)
                    {
                        await logger.LiveLogErrorAsync(hubClientService, $"Inner XML error was {ex.InnerException.Message}", ex.InnerException);
                    }
                }
            }

            return response;
        }

        public Task<ResponseWrapper<IEnumerable<WorkdayImportModel>>> ValidateReportEndpointAsync(CancellationToken cancellationToken)
        {
            var wrapper = new ResponseWrapper<IEnumerable<WorkdayImportModel>>();

            var path = webHostEnvironment.MapPathPhDataRoot(workdayConfig.Value.TestXmlResponsePath);

            if (File.Exists(path))
            {
                wrapper.StatusCode = System.Net.HttpStatusCode.OK;
                wrapper.Success = true;
            }
            else
            {
                wrapper.StatusCode = System.Net.HttpStatusCode.NotFound;
                wrapper.StatusReason = "No file found at the path " + path;
                wrapper.Success = false;
            }

            return Task.FromResult(wrapper);
        }

        public Task<IActionResult> GetRawResponse(CancellationToken cancellationToken)
        {
            var path = webHostEnvironment.MapPathPhDataRoot(workdayConfig.Value.TestXmlResponsePath);

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(path);
            }
            else
            {
                using (FileStream stream = File.Open(path, FileMode.Open))
                {
                    var result = new FileStreamResult(stream, "text/xml")
                    {
                        FileDownloadName = "WorkdayFileResponse.xml"
                    };
                    return Task.FromResult((IActionResult)result);
                }
            }
        }
    }
}
