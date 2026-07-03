using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.ContentApi.Controllers.ThemeSettings.Models;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.ContentApi.Controllers.ThemeSettings;

/// <summary>
/// API controller for managing theme settings.
/// Provides endpoints for updating theme configuration values.
/// </summary>
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.ThemeSettings)]
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("theme-settings")]
public sealed class ThemeSettingsApiController : ApiControllerBase
{
    private readonly ISiteService siteService;
    private readonly IContentService contentService;
    private readonly IContentTypeService contentTypeService;
    private readonly IUmbracoContextFactory umbracoContextFactory;
    private readonly ILogger<ThemeSettingsApiController> logger;

    private const string ThemeSettingsDocTypeAlias = "themeSettings";

    public ThemeSettingsApiController(
        IHttpContextAccessor httpContextAccessor,
        ISiteService siteService,
        IContentService contentService,
        IContentTypeService contentTypeService,
        IUmbracoContextFactory umbracoContextFactory,
        ILogger<ThemeSettingsApiController> logger) : base(httpContextAccessor)
    {
        this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
        this.contentService = contentService ?? throw new ArgumentNullException(nameof(contentService));
        this.contentTypeService = contentTypeService ?? throw new ArgumentNullException(nameof(contentTypeService));
        this.umbracoContextFactory = umbracoContextFactory ?? throw new ArgumentNullException(nameof(umbracoContextFactory));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Updates theme settings properties.
    /// Supports partial updates - only the properties included in the request will be modified.
    /// </summary>
    /// <param name="request">The update request containing property aliases and their new values.</param>
    /// <returns>A response indicating the success or failure of the update operation.</returns>
    /// <remarks>
    /// Property aliases must match valid themeSettings document type properties.
    /// Invalid aliases will be rejected with validation errors.
    /// </remarks>
    [HttpPost("update")]
    [ProducesResponseType(typeof(UpdateThemeSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult UpdateThemeSettings([FromBody] UpdateThemeSettingsRequest request)
    {
        if (request.Properties == null || request.Properties.Count == 0)
        {
            return BadRequest(new UpdateThemeSettingsResponse
            {
                Success = false,
                Message = "At least one property must be provided"
            });
        }

        try
        {
            // Get valid property aliases for themeSettings document type
            var validAliases = GetValidPropertyAliases();
            if (validAliases == null || validAliases.Count == 0)
            {
                return NotFound(new UpdateThemeSettingsResponse
                {
                    Success = false,
                    Message = "ThemeSettings document type not found"
                });
            }

            // Validate all property aliases
            var errors = new List<string>();
            var validProperties = new Dictionary<string, object?>();

            foreach (var kvp in request.Properties)
            {
                if (!validAliases.Contains(kvp.Key))
                {
                    errors.Add($"Invalid property alias: '{kvp.Key}'");
                }
                else
                {
                    validProperties[kvp.Key] = kvp.Value;
                }
            }

            if (errors.Count > 0 && validProperties.Count == 0)
            {
                return BadRequest(new UpdateThemeSettingsResponse
                {
                    Success = false,
                    Message = "All provided property aliases are invalid",
                    Errors = errors
                });
            }

            // Get the themeSettings content node
            int? themeSettingsId = GetThemeSettingsContentId();
            if (themeSettingsId == null)
            {
                return NotFound(new UpdateThemeSettingsResponse
                {
                    Success = false,
                    Message = "ThemeSettings content node not found"
                });
            }

            var content = contentService.GetById(themeSettingsId.Value);
            if (content == null)
            {
                return NotFound(new UpdateThemeSettingsResponse
                {
                    Success = false,
                    Message = "ThemeSettings content not found"
                });
            }

            // Update the properties
            var updatedProperties = new List<string>();
            foreach (var kvp in validProperties)
            {
                var value = ConvertValue(kvp.Value);
                content.SetValue(kvp.Key, value);
                updatedProperties.Add(kvp.Key);
            }

            // Save and publish
            var result = contentService.SaveAndPublish(content);

            if (!result.Success)
            {
                logger.LogWarning(
                    "Failed to save and publish themeSettings: {Result}",
                    result.Result);

                return StatusCode(StatusCodes.Status500InternalServerError, new UpdateThemeSettingsResponse
                {
                    Success = false,
                    Message = $"Failed to save and publish: {result.Result}",
                    UpdatedProperties = updatedProperties,
                    Errors = errors
                });
            }

            logger.LogInformation(
                "Successfully updated {Count} themeSettings properties: {Properties}",
                updatedProperties.Count,
                string.Join(", ", updatedProperties));

            return Ok(new UpdateThemeSettingsResponse
            {
                Success = true,
                Message = errors.Count > 0
                    ? $"Updated {updatedProperties.Count} properties with {errors.Count} invalid aliases skipped"
                    : $"Successfully updated {updatedProperties.Count} properties",
                UpdatedCount = updatedProperties.Count,
                UpdatedProperties = updatedProperties,
                Errors = errors
            });
        }
        catch (Exception ex)
        {
            return InternalError(logger, ex, "updating theme settings");
        }
    }

    private HashSet<string>? GetValidPropertyAliases()
    {
        var contentType = contentTypeService.Get(ThemeSettingsDocTypeAlias);
        if (contentType == null)
        {
            return null;
        }

        return contentType.PropertyTypes.Select(p => p.Alias).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private int? GetThemeSettingsContentId()
    {
        using var context = umbracoContextFactory.EnsureUmbracoContext();

        var siteSettings = siteService.GetSiteSettings();
        var themeSettings = siteSettings.ChildrenForAllCultures?
            .FirstOrDefault(x => x.ContentType.Alias.Equals(ThemeSettingsDocTypeAlias, StringComparison.OrdinalIgnoreCase));

        return themeSettings?.Id;
    }

    private static object? ConvertValue(object? value)
    {
        if (value == null)
        {
            return null;
        }

        // Handle JSON element types that come from System.Text.Json deserialization
        if (value is System.Text.Json.JsonElement jsonElement)
        {
            return jsonElement.ValueKind switch
            {
                System.Text.Json.JsonValueKind.String => jsonElement.GetString(),
                System.Text.Json.JsonValueKind.Number when jsonElement.TryGetInt32(out var intVal) => intVal,
                System.Text.Json.JsonValueKind.Number when jsonElement.TryGetDecimal(out var decVal) => decVal,
                System.Text.Json.JsonValueKind.True => true,
                System.Text.Json.JsonValueKind.False => false,
                System.Text.Json.JsonValueKind.Null => null,
                _ => jsonElement.GetRawText()
            };
        }

        return value;
    }
}
