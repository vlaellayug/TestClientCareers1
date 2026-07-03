using System.Collections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Ph.BasePackage.Configuration;
using Ph.ConfigProviders.Models;
using Ph.ConfigProviders.Sections;
using Ph.ConfigProviders.Services;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.ConfigProviders.Controllers
{
    /// <summary>
    /// Used by the Angular service to edit the DB app settings
    /// </summary>
    [PluginController(SectionConstants.PluginAreaName)]
    public sealed class EditConfigApiController : UmbracoAuthorizedJsonController
    {
        private readonly DatabaseSettingsService databaseSettingsService;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IConfiguration configuration;
        private readonly IHostApplicationLifetime hostApplicationLifetime;
        private readonly bool IsAuthorised;
        private static readonly UnauthorizedAccessException UnauthorizedUserException = new("User is not authorized");

        public EditConfigApiController(IWebHostEnvironment webHostEnvironment, IUmbracoDatabaseFactory umbracoDatabaseFactory, IConfiguration configuration, IHostApplicationLifetime hostApplicationLifetime, IBackOfficeSecurityAccessor backOfficeSecurityAccessor)
        {
            this.webHostEnvironment = webHostEnvironment;
            this.configuration = configuration;
            this.hostApplicationLifetime = hostApplicationLifetime;
            var encryptionKey = Environment.GetEnvironmentVariable(DatabaseSettingsConfig.EncryptionKeyName) ?? 
                throw new InvalidOperationException($"The encryption key {DatabaseSettingsConfig.EncryptionKeyName} was not found");
            this.databaseSettingsService = new DatabaseSettingsService(umbracoDatabaseFactory.ConnectionString ?? 
                throw new InvalidOperationException("No database connection string found"), this.webHostEnvironment.EnvironmentName, encryptionKey);

            this.IsAuthorised = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser?.IsAdmin() ?? false;
        }

        [HttpGet]
        public ConfigSettings GetConfigSettings([FromQuery] string? environment)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            ConfigSettings data = new()
            {
                Settings = databaseSettingsService.GetSettingsListFor(environment)
            };

            return data;
        }

        [HttpGet]
        public DatabaseSettingEdit? GetSetting([FromQuery] string id, [FromQuery] char env)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.GetSetting(id, env);
        }

        [HttpPost]
        public UpdateResponse UpdateSetting([FromBody] DatabaseSettingEdit setting)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.UpdateSetting(setting);
        }

        [HttpPost]
        public UpdateResponse CreateSetting([FromBody] DatabaseSettingEdit setting)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.CreateSetting(setting);
        }

        [HttpPost]
        public async Task<UpdateResponse> UploadFileSetting([FromBody] FileSettingUploadRequest request, CancellationToken cancellationToken)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            if (string.IsNullOrWhiteSpace(request.ContentBase64))
            {
                return new UpdateResponse { Message = "No file content was supplied." };
            }

            byte[] content;

            try
            {
                content = Convert.FromBase64String(request.ContentBase64);
            }
            catch (FormatException)
            {
                return new UpdateResponse { Message = "The uploaded file content was not valid Base64." };
            }

            if (content.Length == 0)
            {
                return new UpdateResponse { Message = "No file content was supplied." };
            }

            var response = await databaseSettingsService.SaveFileAsync(new DatabaseFileSettingSave
            {
                Id = request.Id,
                Env = request.Env,
                Environment = request.Environment,
                UserId = request.UserId,
                Deletable = request.Deletable,
                FileName = request.FileName,
                ContentType = request.ContentType,
                Content = content
            }, cancellationToken);

            return new UpdateResponse
            {
                Success = response.Success,
                Message = response.Message
            };
        }

        [HttpPost]
        public BulkImportResponse ImportSettings([FromBody] BulkImportRequest request)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.ImportSettings(request);
        }

        [HttpPost]
        public BulkImportPreviewResponse PreviewImportSettings([FromBody] BulkImportRequest request)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.PreviewImport(request);
        }

        [HttpPost]
        public UpdateResponse CopySetting([FromBody] CopySettingRequest request)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.CopySetting(request);
        }

        [HttpPost]
        public UpdateResponse DeleteSetting([FromBody] DatabaseSettingEdit setting)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.DeleteSetting(setting.Id, setting.Env);
        }

        [HttpGet]
        public bool Reload()
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            var root = configuration as IConfigurationRoot;
            var provider = root?.Providers.FirstOrDefault(p => p is DatabaseConfigurationProvider);

            if (provider != null)
            {
                provider.Load();
                return true;
            }

            return false;
        }

        [HttpPost]
        public void StopApplication()
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            this.hostApplicationLifetime.StopApplication();
        }

        [HttpGet]
        public bool ValidateEncryptionKey([FromQuery] string key) => databaseSettingsService.ValidateEncryptionKey(key);

        [HttpGet]
        public string? GetEncryptedValue([FromQuery] string key, [FromQuery] string id, [FromQuery] char env)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            return databaseSettingsService.GetEncryptedValue(key, id, env);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadFileSetting([FromQuery] string key, [FromQuery] string id, [FromQuery] char env, CancellationToken cancellationToken)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            if (!databaseSettingsService.ValidateEncryptionKey(key))
            {
                return Unauthorized();
            }

            var file = await databaseSettingsService.GetFileAsync(id, env, cancellationToken);

            if (file == null)
            {
                return NotFound();
            }

            return File(file.Content, file.ContentType ?? "application/octet-stream", file.FileName);
        }

        [HttpPost]
        public List<KeyValuePair<string, string?>> GetEnvironmentVariables([FromBody] EnvironmentRequest request)
        {
            if (!this.IsAuthorised) throw UnauthorizedUserException;

            // Access the key from the request object
            bool isValid = databaseSettingsService.ValidateEncryptionKey(request.PassedKey ?? string.Empty);

            var values = Environment.GetEnvironmentVariables();

            List<KeyValuePair<string, string?>> env = new(values.Count);

            foreach (DictionaryEntry entry in values)
            {
                var key = entry.Key.ToString() ?? string.Empty;

                if (key.Equals(DatabaseSettingsConfig.EncryptionKeyName, StringComparison.OrdinalIgnoreCase) || key.StartsWith("Happydance", StringComparison.OrdinalIgnoreCase))
                    continue;

                var value = entry.Value?.ToString() ?? string.Empty;

                if (!isValid)
                {
                    value = RedactString(value);
                }

                env.Add(new KeyValuePair<string, string?>(key, value));
            }

            return env;
        }

        private static string RedactString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            return new string('*', input.Length);
        }
    }
}
