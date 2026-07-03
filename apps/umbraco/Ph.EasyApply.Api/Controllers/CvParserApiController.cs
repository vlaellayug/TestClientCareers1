using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Constants;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Attributes;
using Ph.EasyApply.Api.Filters;
using Ph.EasyApply.Api.Models;
using Ph.EasyApply.CvParsing;
using Ph.EasyApply.Helpers;

namespace Ph.EasyApply.Api.Controllers
{
    /// <summary>
    /// Provides application API endpoints for parsing CV payloads into normalized candidate data.
    /// </summary>
    [ApiVersion(ApplicationApiConstants.Version.V1)]
    [ApiExplorerSettings(GroupName = ApplicationApiConstants.RouteGroup.Application)]
    [VersionedApplicationApiRoute(ApplicationApiConstants.Path.Parse)]
    [ServiceFilter(typeof(ConditionalAntiforgeryFilter))]
    [ApiController]
    [Produces("application/json")]
    public sealed class CvParserApiController : ControllerBase
    {
        private readonly IApplicationCvParsingService cvParsingService;
        private readonly ILogger<CvParserApiController> logger;
        private readonly FeaturesConfig featureConfig;

        private const int MaxFileSize = 10 * 1024 * 1024;

        private static readonly string validFormProviders = string.Join(", ", Enum.GetNames<ApplicationFormProvider>());

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".docx",
            ".txt",
            ".rtf"
        };

        private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "text/plain",
            "application/rtf",
            "text/rtf",
            "application/x-rtf"
        };

        public CvParserApiController(IApplicationCvParsingService cvParsingService, ILogger<CvParserApiController> logger, IOptions<FeaturesConfig> featureConfig)
        {
            this.cvParsingService = cvParsingService;
            this.logger = logger;
            this.featureConfig = featureConfig.Value;
        }

        /// <summary>
        /// Uploads a CV file and returns parsed candidate data.
        /// </summary>
        /// <param name="request">The multipart form payload containing the CV file.</param>
        /// <param name="languageCode">Optional language hint used to guide parsing.</param>
        /// <param name="ct">The cancellation token for the request.</param>
        /// <returns>A normalized candidate payload extracted from the uploaded CV.</returns>
        /// <remarks>
        /// Accepts a single multipart/form-data file upload. Supported file types are PDF, DOCX, TXT, and RTF.
        /// Returns 503 when the <c>Features:CVParsing</c> flag is disabled.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.Cv)]
        [RequestSizeLimit(MaxFileSize)]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApplicationCvParseResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ParseCv([FromForm] ParseCvFormRequest request, [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode, CancellationToken ct)
        {
            var file = request?.File;

            var disabledResult = GetDisabledResponse();
            if (disabledResult is not null)
            {
                return disabledResult;
            }

            var fileValidationResult = ValidateFile(file);
            if (fileValidationResult is not null)
            {
                return fileValidationResult;
            }

            if (file is null)
            {
                return BadRequest(CreateProblemDetails(StatusCodes.Status400BadRequest, "Missing file", "No CV file uploaded."));
            }

            try
            {
                await using var stream = file.OpenReadStream();

                var result = await cvParsingService.ParseAsync(new ApplicationCvParseRequest
                {
                    FileStream = stream,
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    LanguageCode = LanguageHelper.NormalizeLanguageCode(languageCode),
                    Provider = featureConfig.ApplicationFormProvider
                }, ct);

                logger.LogInformation("Parsed CV {FileName} of type {ContentType} through the generic parser route.", file.FileName, file.ContentType);

                return Ok(BuildSuccessResponse(result, GetContentTypeMismatchWarning(file.FileName, file.ContentType)));
            }
            catch (CvParsingValidationException ex)
            {
                logger.LogWarning(ex, "Invalid CV upload for file {FileName} {ContentType}.", file.FileName, file.ContentType);

                return BadRequest(CreateProblemDetails(
                    StatusCodes.Status400BadRequest,
                    "Invalid CV upload",
                    ex.Message));
            }
            catch (UnsupportedCvFormatException ex)
            {
                logger.LogWarning(ex, "Unsupported CV upload for file {FileName} {ContentType}.", file.FileName, file.ContentType);

                return StatusCode(StatusCodes.Status415UnsupportedMediaType, CreateProblemDetails(
                    StatusCodes.Status415UnsupportedMediaType,
                    "Unsupported file type",
                    ex.Message));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                logger.LogInformation("CV parsing was cancelled for file {FileName}.", file.FileName);

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An unexpected error occurred while parsing the generic CV upload for file {FileName} {ContentType}.", file.FileName, file.ContentType);

                return StatusCode(StatusCodes.Status500InternalServerError, CreateProblemDetails(
                    StatusCodes.Status500InternalServerError,
                    "CV parsing failed",
                    "An unexpected error occurred while parsing the CV."));
            }
        }

        /// <summary>
        /// Parses a base64-encoded CV payload and returns normalized candidate data.
        /// </summary>
        /// <param name="request">The JSON payload containing the base64 file contents and file metadata.</param>
        /// <param name="languageCode">Optional language hint used to guide parsing.</param>
        /// <param name="ct">The cancellation token for the request.</param>
        /// <returns>A normalized candidate payload extracted from the supplied CV contents.</returns>
        /// <remarks>
        /// Use this endpoint when the client already holds the file as base64 rather than sending multipart form data.
        /// Returns 503 when the <c>Features:CVParsing</c> flag is disabled.
        /// </remarks>
        [HttpPost(ApplicationApiConstants.Path.CvBase64)]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(ApplicationCvParseResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ParseCvBase64([FromBody] ApplicationCvParseBase64ApiRequest request, [FromHeader(Name = HttpHeaderNames.AcceptLanguage)] string? languageCode, CancellationToken ct)
        {
            var disabledResult = GetDisabledResponse();
            if (disabledResult is not null)
            {
                return disabledResult;
            }

            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var metadataValidationResult = ValidateFileMetadata(request.FileName, request.ContentType);
            if (metadataValidationResult is not null)
            {
                return metadataValidationResult;
            }

            ApplicationFormProvider? provider = null;

            if (!string.IsNullOrWhiteSpace(request.Provider))
            {
                if (!Enum.TryParse<ApplicationFormProvider>(request.Provider, ignoreCase: true, out var parsedProvider))
                {
                    return BadRequest(CreateProblemDetails(
                        StatusCodes.Status400BadRequest,
                        "Invalid provider",
                        $"The specified provider '{request.Provider}' is not valid. It should be one of {validFormProviders} or leave empty for default."));
                }

                provider = parsedProvider;
            }

            var normalizedLanguageCode =
                LanguageHelper.NormalizeLanguageCode(languageCode) ??
                LanguageHelper.NormalizeLanguageCode(request.LanguageCode);

            try
            {
                var result = await cvParsingService.ParseBase64Async(new ApplicationCvParseBase64Request
                {
                    Base64 = request.Base64,
                    FileName = request.FileName,
                    ContentType = request.ContentType,
                    Provider = provider,
                    LanguageCode = normalizedLanguageCode
                }, ct);

                logger.LogInformation("Parsed base64 CV {FileName} of type {ContentType} through the generic parser route.", request.FileName, request.ContentType);

                return Ok(BuildSuccessResponse(result, GetContentTypeMismatchWarning(request.FileName, request.ContentType)));
            }
            catch (CvParsingValidationException ex)
            {
                logger.LogWarning(ex, "Invalid base64 CV payload for file {FileName} {ContentType}.", request.FileName, request.ContentType);

                return BadRequest(CreateProblemDetails(StatusCodes.Status400BadRequest, "Invalid CV payload", ex.Message));
            }
            catch (UnsupportedCvFormatException ex)
            {
                logger.LogWarning(ex, "Unsupported base64 CV payload for file {FileName} {ContentType}.", request.FileName, request.ContentType);

                return StatusCode(StatusCodes.Status415UnsupportedMediaType, CreateProblemDetails(
                    StatusCodes.Status415UnsupportedMediaType,
                    "Unsupported file type",
                    ex.Message));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                logger.LogInformation("Base64 CV parsing was cancelled for file {FileName}.", request.FileName);

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An unexpected error occurred while parsing the generic base64 CV payload for file {FileName} {ContentType}.", request.FileName, request.ContentType);

                return StatusCode(StatusCodes.Status500InternalServerError, CreateProblemDetails(
                    StatusCodes.Status500InternalServerError,
                    "CV parsing failed",
                    "An unexpected error occurred while parsing the CV."));
            }
        }

        private ObjectResult? GetDisabledResponse()
        {
            if (featureConfig.CvParsing)
            {
                return null;
            }

            return StatusCode(StatusCodes.Status503ServiceUnavailable, CreateProblemDetails(
                StatusCodes.Status503ServiceUnavailable,
                "CV parsing unavailable",
                "CV parsing is currently disabled."));
        }

        private IActionResult? ValidateFile(IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                return BadRequest(CreateProblemDetails(
                    StatusCodes.Status400BadRequest,
                    "Missing file",
                    "No CV file uploaded."));
            }

            if (file.Length > MaxFileSize)
            {
                return BadRequest(CreateProblemDetails(
                    StatusCodes.Status400BadRequest,
                    "File too large",
                    $"File too large - max size is {MaxFileSize / (1024 * 1024)} MB."));
            }

            return ValidateFileMetadata(file.FileName, file.ContentType);
        }

        private IActionResult? ValidateFileMetadata(string? fileName, string? contentType)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return BadRequest(CreateProblemDetails(
                    StatusCodes.Status400BadRequest,
                    "Missing file name",
                    "A file name is required."));
            }

            var extension = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(extension))
            {
                return BadRequest(CreateProblemDetails(
                    StatusCodes.Status400BadRequest,
                    "Missing file extension",
                    "The file must include a supported extension."));
            }

            if (!AllowedExtensions.Contains(extension))
            {
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, CreateProblemDetails(
                    StatusCodes.Status415UnsupportedMediaType,
                    "Unsupported file type",
                    "Unsupported file type - use PDF, Word (.docx), plain text (.txt) or RTF (.rtf)."));
            }

            var normalizedMime = NormalizeMimeType(contentType);
            if (!string.IsNullOrWhiteSpace(normalizedMime) && !AllowedMimeTypes.Contains(normalizedMime))
            {
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, CreateProblemDetails(
                    StatusCodes.Status415UnsupportedMediaType,
                    "Unsupported media type",
                    "Unsupported file type - use PDF, Word (.docx), plain text (.txt) or RTF (.rtf)."));
            }

            return null;
        }

        private static string? NormalizeMimeType(string? contentType)
        {
            if (string.IsNullOrWhiteSpace(contentType))
            {
                return null;
            }

            return MediaTypeHeaderValue.TryParse(contentType, out var parsed)
                ? parsed.MediaType.Value
                : contentType.Trim();
        }

        private static string? GetContentTypeMismatchWarning(string fileName, string? contentType)
        {
            var normalizedMime = NormalizeMimeType(contentType);
            if (string.IsNullOrWhiteSpace(normalizedMime))
            {
                return null;
            }

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            return extension switch
            {
                ".pdf" when !string.Equals(normalizedMime, "application/pdf", StringComparison.OrdinalIgnoreCase)
                    => "The uploaded content type does not match the file extension.",
                ".docx" when !string.Equals(normalizedMime, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", StringComparison.OrdinalIgnoreCase)
                    => "The uploaded content type does not match the file extension.",
                ".txt" when !string.Equals(normalizedMime, "text/plain", StringComparison.OrdinalIgnoreCase)
                    => "The uploaded content type does not match the file extension.",
                ".rtf" when normalizedMime is not ("application/rtf" or "text/rtf" or "application/x-rtf")
                    => "The uploaded content type does not match the file extension.",
                _ => null
            };
        }

        private ProblemDetails CreateProblemDetails(int statusCode, string title, string detail)
        {
            return new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = HttpContext.Request.Path
            };
        }

        private static ApplicationCvParseResponse BuildSuccessResponse(ApplicationCvParseResult result, string? additionalWarning = null)
        {
            var warnings = result.Warnings?.ToList() ?? [];

            if (!string.IsNullOrWhiteSpace(additionalWarning))
            {
                warnings.Add(additionalWarning);
            }

            return new ApplicationCvParseResponse
            {
                Success = true,
                Data = result.Data,
                Warnings = warnings,
                Provider = result.Provider?.ToString()
            };
        }
    }
}
