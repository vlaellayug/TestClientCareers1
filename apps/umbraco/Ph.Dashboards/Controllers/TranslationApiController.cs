using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.Cognition.Translation;
using Ph.Cognition.Translation.Models;
using Ph.Cognition.Translation.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// Used for auto translating items using the Microsoft Translation service
    /// </summary>
    [PluginController("PhTranslate")]
    public sealed class TranslationApiController : UmbracoAuthorizedJsonController
    {
        private readonly IDictionaryTranslationService dictionaryTranslationService;
        private readonly IOptions<TranslationConfig> configOptions;

        public TranslationApiController(IDictionaryTranslationService dictionaryTranslationService, IOptions<TranslationConfig> options)
        {
            this.dictionaryTranslationService = dictionaryTranslationService ?? throw new ArgumentNullException(nameof(dictionaryTranslationService));
            this.configOptions = options;
        }


        /// <summary>
        /// API endpoint for translating all empty dictionary items from the default language
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhTranslate/TranslationApi/TranslateAll?fromCulture=en&overwrite=false
        /// </remarks>
        [HttpPost]
        public async Task<DictionaryTranslationResponse> TranslateAll(string? fromCulture = null, bool overwrite = false, CancellationToken cancellationToken = default)
        {
            return await this.dictionaryTranslationService.TranslateDictionary(fromCulture, overwrite, cancellationToken);
        }

        /// <summary>
        /// Gets all languages
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhTranslate/TranslationApi/GetLanguages
        /// </remarks>
        [HttpGet]
        public IEnumerable<ILanguage> GetLanguages()
        {
            return this.dictionaryTranslationService.GetAllLanguages();
        }

        /// <summary>
        /// Validates an uploaded dictionary import CSV and returns a preview without writing to the database.
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhTranslate/TranslationApi/PreviewImport
        /// </remarks>
        [HttpPost]
        public async Task<DictionaryImportPreviewResponse> PreviewImport([FromBody] DictionaryImportRequest request, CancellationToken cancellationToken = default)
        {
            if (!TryDecodeCsv(request, out var bytes, out var error))
            {
                return new DictionaryImportPreviewResponse { IsValid = false, ValidationMessage = error };
            }

            using var stream = new MemoryStream(bytes);
            return await this.dictionaryTranslationService.PreviewImportAsync(stream, request.Overwrite, cancellationToken);
        }

        /// <summary>
        /// Imports dictionary items from an uploaded CSV. Continues on per-row errors and reports them at the end.
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhTranslate/TranslationApi/RunImport
        /// </remarks>
        [HttpPost]
        public async Task<DictionaryImportResult> RunImport([FromBody] DictionaryImportRequest request, CancellationToken cancellationToken = default)
        {
            if (!TryDecodeCsv(request, out var bytes, out var error))
            {
                return new DictionaryImportResult { IsValid = false, ValidationMessage = error };
            }

            using var stream = new MemoryStream(bytes);
            return await this.dictionaryTranslationService.RunImportAsync(stream, request.Overwrite, cancellationToken);
        }

        /// <summary>
        /// Decodes the Base64 CSV payload, returning false with a message when invalid.
        /// </summary>
        private static bool TryDecodeCsv(DictionaryImportRequest? request, out byte[] bytes, out string error)
        {
            bytes = Array.Empty<byte>();
            error = string.Empty;

            if (request == null || string.IsNullOrWhiteSpace(request.ContentBase64))
            {
                error = "No file was uploaded.";
                return false;
            }

            if (!string.IsNullOrEmpty(request.FileName) && !request.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                error = "Please upload a .csv file.";
                return false;
            }

            try
            {
                bytes = Convert.FromBase64String(request.ContentBase64);
            }
            catch (FormatException)
            {
                error = "The uploaded file could not be read.";
                return false;
            }

            if (bytes.Length == 0)
            {
                error = "No file was uploaded.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// API endpoint for checking the config is OK
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/PhTranslate/TranslationApi/CheckConfiguration
        /// </remarks>
        [HttpGet]
        public ConfigurationResponse CheckConfiguration()
        {
            if (configOptions == null || configOptions.Value == null || !configOptions.Value.IsConfigured())
            {
                return new ConfigurationResponse()
                {
                    Ok = false,
                    Message = "You need to set the TranslatorApiEndpoint and TranslatorApiKey in your configuration settings before you can use this. Please consult the documentation."
                };
            }

            return new ConfigurationResponse()
            {
                Ok = true
            };
        }

        public class ConfigurationResponse
        {
            public bool Ok { get; set; }

            public string Message { get; set; } = string.Empty;
        }
    }
}
