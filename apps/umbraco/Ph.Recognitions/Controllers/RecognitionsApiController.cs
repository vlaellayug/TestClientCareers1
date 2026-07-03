using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Recognitions.Authentication;
using Ph.Recognitions.Models;
using Ph.Recognitions.Models.Create;
using Ph.Recognitions.Services;
using System.Text.Json;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.Recognitions.Controllers
{
    [Route("RecognitionsApi/[action]")]
    public class RecognitionsApiController : UmbracoApiController
    {
        private readonly IStorageService _storageService;
        private readonly ILogger<RecognitionsApiController> _logger;
        private readonly IOptions<FeaturesConfig> _featuresConfig;

        public RecognitionsApiController(IStorageService storageService, ILogger<RecognitionsApiController> logger, IOptions<FeaturesConfig> featuresConfig)
        {
            _storageService = storageService;
            _logger = logger;
            _featuresConfig = featuresConfig;
        }

        [EnableCors(RecognitionsConfig.CorsPolicyName)]
        [HttpPost]
        [ProducesResponseType(typeof(CreateRecognitionResponseModel), StatusCodes.Status200OK)]
        [ApiKeyAuthorization]
        public IActionResult Create(CreateRecognitionRequestModel model)
        {
            if (!_featuresConfig.Value.Recognitions)
            {
                return Unauthorized("Recognitions feature is disabled.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(GetModelStateError());
            }

            var recognition = new Recognition
            {
                RecipientsEmail = model.RecipientsEmail,
                CreatedDate = DateTime.UtcNow,
                Message = model.Message,
                Name = model.Name,
                Pillar = model.Pillar,
                Position = model.Position,
                RecipientsName = model.RecipientsName
            };

            try
            {
                var response = _storageService.CreateRecognition(recognition);

                var mapped = CreateRecognitionResponseModel.Map(response);

                return Ok(mapped);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Can't create a recognition. JSON value: {json}", JsonSerializer.Serialize(model));
                return BadRequest("Can't create a recogntion");
            }
        }

        [HttpGet]
        [EnableCors(RecognitionsConfig.CorsPolicyName)]
        [ProducesResponseType(typeof(List<Recognition>), StatusCodes.Status200OK)]
        [ApiKeyAuthorization]
        public IActionResult Get(bool visible = true, bool approved = true)
        {
            if (!_featuresConfig.Value.Recognitions)
            {
                return Unauthorized("Recognitions feature is disabled.");
            }

            var recognitions = _storageService.GetRecognitions(visible, approved);

            return Ok(recognitions);
        }

        private string GetModelStateError()
        {
            var errorMessages = ModelState
                                    .SelectMany(x => x.Value != null ? x.Value.Errors : [])
                                    .Select(x => x.Exception?.Message ?? x.ErrorMessage);
            return string.Join(", ", errorMessages);
        }
    }
}
