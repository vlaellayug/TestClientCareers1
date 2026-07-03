using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.Recognitions.Models;
using Ph.Recognitions.Models.Dashboard;
using Ph.Recognitions.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.Recognitions.Controllers
{
    [PluginController(RecognitionsConfig.SectionName)]
    public class RecognitionsBackOfficeApiController : UmbracoAuthorizedApiController
    {
        private readonly IStorageService _storageService;
        private readonly ILogger<RecognitionsApiController> _logger;
        private readonly IEmailBuilderService _emailBuilderService;
        private readonly IMailService _mailService;

        public RecognitionsBackOfficeApiController(IStorageService storageService, ILogger<RecognitionsApiController> logger, IEmailBuilderService emailBuilderService, IMailService mailService)
        {
            _storageService = storageService;
            _logger = logger;
            _emailBuilderService = emailBuilderService;
            _mailService = mailService;
        }

        /// <summary>
        /// Gets a paginated list of recognitions
        /// </summary>
        /// <param name="page"></param>
        /// <param name="pageSize"></param>
        /// <param name="searchQuery"></param>
        /// <param name="visibility"></param>
        /// <param name="isApproved"></param>
        /// <returns></returns>
        public IActionResult GetRecognitions(
            int page = 1,
            int pageSize = 50,
            string searchQuery = "",
            bool? visibility = null,
            bool? isApproved = null,
            bool? emailSent = null)
        {
            var response = _storageService.GetDashboardRecognitions(page, pageSize, searchQuery, visibility, isApproved, emailSent);

            return new JsonResult(response);
        }

        /// <summary>
        /// Gets a recognition by id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public IActionResult GetRecognitionById(int id)
        {
            var recognition = _storageService.GetRecognition<DashboardRecognition>(id);

            if (recognition == null)
                return NotFound();

            return new JsonResult(recognition);
        }

        /// <summary>
        /// Updates the message, approved date, and visibility of a recognition
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPut]
        public IActionResult UpdateRecognition(DashboardUpdateRecognitionRequest request)
        {
            var recognition = _storageService.GetRecognition<DashboardRecognition>(request.Id);
            if (recognition == null)
            {
                return BadRequest("Recognition does not exist!");
            }

            if (recognition.Message != request.Message)
            {
                recognition.Message = request.Message;
                recognition.UpdatedDateUtc = DateTime.UtcNow;
            }

            var isApproved = request.Approve == "1";
            if (isApproved)
            {
                if (!recognition.ApprovedDateUtc.HasValue)
                {
                    recognition.ApprovedDateUtc = DateTime.UtcNow;
                }
            }
            else
            {
                recognition.ApprovedDateUtc = null;
            }

            recognition.Visible = request.Visible == "1";

            try
            {
                _storageService.UpdateRecognition(recognition);

                return new JsonResult(recognition);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating recognition. JSON value: {json}", JsonSerializer.Serialize(request));
                return BadRequest("Error updating recognition");
            }
        }

        /// <summary>
        /// Deletes a recognition by id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpDelete]
        public bool DeleteRecognition(int id)
        {
            return _storageService.DeleteRecognition(id) > 0;
        }

        [HttpPost]
        public async Task<IActionResult> SendEmail(int id, CancellationToken cancellationToken = default)
        {
            var recognition = _storageService.GetRecognition<Recognition>(id);

            if (recognition == null)
            {
                return BadRequest("Id does not exist!");
            }

            try
            {
                var htmlContent = _emailBuilderService.GetEmailContentFor(recognition);
                var subject = _emailBuilderService.GetEmailSubjectFor(recognition);
                var from = _emailBuilderService.GetFromEmailAddress();

                var message = new EmailMessage(recognition.RecipientsEmail, subject, htmlContent);

                await _mailService.SendEmailAsync(from, message, handleExceptions: false, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "There was an error sending the email to {recipient}. JSON value: {json}", recognition.RecipientsEmail, JsonSerializer.Serialize(recognition));
                return BadRequest($"There was an error sending the email to {recognition.RecipientsEmail} - {ex.Message}");
            }

            try
            {
                recognition.EmailSentDate = DateTime.UtcNow;
                _storageService.UpdateRecognition(recognition);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email was sent, but there was an error updating the record in the database. JSON value: {json}", JsonSerializer.Serialize(recognition));
                return BadRequest("Email was sent, but there was an error updating the record in the database.");
            }


            return Ok();
        }
    }
}
