using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Gets metadata related info from SAP, such as what fields are in what application templates
    /// </summary>
    public class SapMetadataService : SapRestServiceBase, ISuccessFactorsMetadataService
    {
        private static readonly TimeSpan MetadataCacheDuration = TimeSpan.FromMinutes(30);
        private static readonly byte[] TemplatePrefix = "JobAppTemplate_"u8.ToArray();
        private static readonly SemaphoreSlim MetadataFileLock = new(1, 1);
        private const string ApplyTemplateNamesCacheKey = "HD:SuccessFactors:Metadata:ApplyTemplateNames";
        private const string JobApplicationFieldsCacheKey = "HD:SuccessFactors:Metadata:JobApplicationFields";
        private readonly string jsonFilePath;
        private readonly IMemoryCache memoryCache;
        private readonly SuccessFactorsMetadataRestClient metadataRestClient;

        public SapMetadataService(SuccessFactorsRestClient restClient, SuccessFactorsMetadataRestClient metadataRestClient, IOptions<SuccessFactorsConfig> config, IImportHubClientService hubClientService, ILogger<SapMetadataService> logger, IWebHostEnvironment webHostEnvironment, IMemoryCache memoryCache)
            : base(restClient, config, hubClientService, logger)
        {
            jsonFilePath = webHostEnvironment.MapFromAppParent("SAP/metadata.json");
            var directory = Path.GetDirectoryName(jsonFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            this.metadataRestClient = metadataRestClient;
            this.memoryCache = memoryCache;
        }

        /// <summary>
        /// Reads Entity JSON metadata from SAP and caches to a file as this is large.
        /// </summary>
        public async Task<bool> GetAllEntities(CancellationToken cancellationToken = default)
        {
            if (File.Exists(jsonFilePath))
            {
                return true;
            }

            await MetadataFileLock.WaitAsync(cancellationToken);
            try
            {
                if (File.Exists(jsonFilePath))
                {
                    return true;
                }

                var response = await metadataRestClient.Get("Entity", cancellationToken: cancellationToken);

                if (response.Success && !string.IsNullOrWhiteSpace(response.Json))
                {
                    await WriteMetadataFileAsync(response.Json, cancellationToken);
                    return true;
                }

                logger.LogWarning(
                    "Failed to fetch SuccessFactors entity metadata. Status: {StatusCode} {StatusReason}. Error: {ErrorMessage}",
                    response.StatusCode,
                    response.StatusReason,
                    response.ErrorMessage);

                return false;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to refresh SuccessFactors entity metadata cache at {MetadataPath}", jsonFilePath);
                return false;
            }
            finally
            {
                MetadataFileLock.Release();
            }
        }

        private async Task WriteMetadataFileAsync(string json, CancellationToken cancellationToken)
        {
            var tempFilePath = $"{jsonFilePath}.{Guid.NewGuid():N}.tmp";

            try
            {
                await IOHelper.WriteFileWithRetriesAsync(tempFilePath, json, cancellationToken: cancellationToken);
                File.Move(tempFilePath, jsonFilePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
        }

        /// <summary>
        /// Gets the job application template names eg. JobAppTemplate_xxxxxxx
        /// </summary>
        public async Task<List<string>> GetApplyTemplateNamesStreaming(CancellationToken cancellationToken = default)
        {
            if (memoryCache.TryGetValue<List<string>>(ApplyTemplateNamesCacheKey, out var cachedTemplateNames) && cachedTemplateNames != null)
            {
                return [.. cachedTemplateNames];
            }

            var success = await GetAllEntities(cancellationToken);

            if (!success)
            {
                return [];
            }

            var templateNames = new HashSet<string>(StringComparer.Ordinal);

            const int bufferSize = 256 * 1024;
            byte[] buffer = new byte[bufferSize];
            var state = new JsonReaderState();
            int leftover = 0;

            using var fs = new FileStream(
                jsonFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize,
                FileOptions.SequentialScan);

            while (true)
            {
                if (leftover == buffer.Length)
                {
                    throw new JsonException("A JSON token exceeded the buffer size.");
                }

                int bytesRead = await fs.ReadAsync(buffer.AsMemory(leftover), cancellationToken);
                int totalAvailable = leftover + bytesRead;
                bool isFinalBlock = bytesRead == 0;

                if (totalAvailable == 0)
                {
                    break;
                }

                var (newState, newLeftover) = ProcessChunk(
                    buffer.AsSpan(0, totalAvailable),
                    isFinalBlock,
                    state,
                    templateNames);

                state = newState;
                leftover = newLeftover;

                if (leftover > 0)
                {
                    buffer.AsSpan(totalAvailable - leftover, leftover).CopyTo(buffer);
                }

                if (isFinalBlock)
                {
                    break;
                }
            }

            var results = templateNames.ToList();
            memoryCache.Set(ApplyTemplateNamesCacheKey, results, MetadataCacheDuration);

            return [.. results];
        }

        /// <summary>
        /// Gets fields from a specific JobAppTemplate_* entity.
        /// Use this for form presence/labels/requiredness.
        /// </summary>
        public async Task<List<SapTemplateField>> GetTemplateFields(string templateEntityName, bool requiredOnly = false, CancellationToken cancellationToken = default)
        {
            var cacheKey = GetTemplateFieldsCacheKey(templateEntityName, requiredOnly);

            if (memoryCache.TryGetValue<List<SapTemplateField>>(cacheKey, out var cachedFields) && cachedFields != null)
            {
                return [.. cachedFields];
            }

            var endpoint = $"Entity('{templateEntityName}')";
            var response = await restClient.Get(endpoint, cancellationToken: cancellationToken);

            if (!response.Success || string.IsNullOrWhiteSpace(response.Json))
            {
                logger.LogError("Failed to fetch metadata for template {Template}", templateEntityName);
                return [];
            }

            using var doc = JsonDocument.Parse(response.Json);
            var root = doc.RootElement.GetProperty("d");

            var fields = new List<SapTemplateField>();

            ProcessTemplatePropertyArray(root, "keyProperties", SapTemplateFieldKind.Key, fields);
            ProcessTemplatePropertyArray(root, "nonNavigationProperties", SapTemplateFieldKind.NonNavigation, fields);
            ProcessTemplatePropertyArray(root, "navigationProperties", SapTemplateFieldKind.Navigation, fields);

            var deduped = fields
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            var results = requiredOnly
                ? deduped.Where(f => f.Required).ToList()
                : deduped;

            memoryCache.Set(cacheKey, results, MetadataCacheDuration);

            return [.. results];
        }

        /// <summary>
        /// Gets all templates and their template fields.
        /// </summary>
        public async Task<List<ApplyTemplateDefinition>> GetAllApplyTemplateFields(bool requiredOnly = false, CancellationToken cancellationToken = default)
        {
            var templates = await GetApplyTemplateNamesStreaming(cancellationToken);
            var collection = new List<ApplyTemplateDefinition>(templates.Count);

            foreach (var template in templates)
            {
                var fields = await GetTemplateFields(template, requiredOnly, cancellationToken);
                collection.Add(new ApplyTemplateDefinition(template, fields));
            }

            return collection;
        }

        /// <summary>
        /// Gets fields from the JobApplication entity.
        /// Use this for actual write semantics.
        /// </summary>
        public async Task<List<SapApplicationField>> GetJobApplicationFields(CancellationToken cancellationToken = default)
        {
            if (memoryCache.TryGetValue<List<SapApplicationField>>(JobApplicationFieldsCacheKey, out var cachedFields) && cachedFields != null)
            {
                return [.. cachedFields];
            }

            var response = await restClient.Get("Entity('JobApplication')", cancellationToken: cancellationToken);

            if (!response.Success || string.IsNullOrWhiteSpace(response.Json))
            {
                logger.LogError("Failed to fetch metadata for JobApplication");
                return [];
            }

            using var doc = JsonDocument.Parse(response.Json);
            var root = doc.RootElement.GetProperty("d");

            var fields = new List<SapApplicationField>();

            ProcessApplicationPropertyArray(root, "keyProperties", SapTemplateFieldKind.Key, fields);
            ProcessApplicationPropertyArray(root, "nonNavigationProperties", SapTemplateFieldKind.NonNavigation, fields);
            ProcessApplicationPropertyArray(root, "navigationProperties", SapTemplateFieldKind.Navigation, fields);

            var results = fields
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            memoryCache.Set(JobApplicationFieldsCacheKey, results, MetadataCacheDuration);

            return [.. results];
        }

        /// <summary>
        /// Gets the definitive merged view for a single template.
        /// Template decides what is on the form and what is required.
        /// JobApplication decides what is actually writable.
        /// </summary>
        public async Task<List<CombinedApplyField>> GetMergedApplyFields(string templateEntityName, CancellationToken cancellationToken = default)
        {
            var resolvedTemplateName = await ResolveTemplateEntityName(templateEntityName, cancellationToken);
            if (string.IsNullOrWhiteSpace(resolvedTemplateName))
            {
                return [];
            }

            var templateFields = await GetTemplateFields(resolvedTemplateName, false, cancellationToken);
            var applicationFields = await GetJobApplicationFields(cancellationToken);

            return MergeForTemplateOnly(templateFields, applicationFields);
        }

        /// <summary>
        /// Resolves the caller-supplied template name to an actual <c>JobAppTemplate_*</c> entity.
        /// </summary>
        /// <remarks>
        /// Callers build the name as <c>JobAppTemplate_{appTemplateId}</c>, but the numeric
        /// <c>appTemplateId</c> from the requisition does not match the entity name SAP exposes
        /// (e.g. <c>JobAppTemplate_Application_Template</c>). When the requested name is not a real
        /// entity, fall back to the single available template if there is exactly one; otherwise
        /// return null so the caller can use the conservative core field set instead.
        /// </remarks>
        private async Task<string?> ResolveTemplateEntityName(string templateEntityName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(templateEntityName))
            {
                return null;
            }

            var templateNames = await GetApplyTemplateNamesStreaming(cancellationToken);
            if (templateNames.Count == 0)
            {
                return templateEntityName;
            }

            var exactMatch = templateNames.FirstOrDefault(name => string.Equals(name, templateEntityName, StringComparison.OrdinalIgnoreCase));
            if (exactMatch != null)
            {
                return exactMatch;
            }

            if (templateNames.Count == 1)
            {
                logger.LogInformation(
                    "SuccessFactors template '{Requested}' is not a known apply-template entity; using the only available template '{Resolved}'.",
                    templateEntityName, templateNames[0]);
                return templateNames[0];
            }

            logger.LogWarning(
                "SuccessFactors template '{Requested}' could not be resolved to one of {Count} apply-template entities. Falling back to core fields.",
                templateEntityName, templateNames.Count);
            return null;
        }

        /// <summary>
        /// Gets merged field definitions for all templates.
        /// </summary>
        public async Task<Dictionary<string, List<CombinedApplyField>>> GetAllMergedApplyFields(CancellationToken cancellationToken = default)
        {
            var templates = await GetApplyTemplateNamesStreaming(cancellationToken);
            var applicationFields = await GetJobApplicationFields(cancellationToken);

            var results = new Dictionary<string, List<CombinedApplyField>>(StringComparer.OrdinalIgnoreCase);

            foreach (var template in templates)
            {
                var templateFields = await GetTemplateFields(template, false, cancellationToken);
                results[template] = MergeForTemplateOnly(templateFields, applicationFields);
            }

            return results;
        }

        public static List<CombinedApplyField> MergeForTemplateOnly(IEnumerable<SapTemplateField> templateFields, IEnumerable<SapApplicationField> applicationFields)
        {
            var applicationByName = applicationFields
                .GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var results = new List<CombinedApplyField>();

            foreach (var templateField in templateFields)
            {
                applicationByName.TryGetValue(templateField.Name, out var applicationField);

                results.Add(new CombinedApplyField(
                    Name: templateField.Name,
                    Label: templateField.Label,
                    Type: applicationField?.Type ?? templateField.Type,
                    TemplateRequired: templateField.Required,
                    TemplateViewable: templateField.Viewable,
                    ApplicationRequired: applicationField?.Required ?? false,
                    ApplicationInsertable: applicationField?.Insertable ?? false,
                    ApplicationUpdatable: applicationField?.Updatable ?? false,
                    ApplicationUpsertable: applicationField?.Upsertable ?? false,
                    ApplicationViewable: applicationField?.Viewable ?? false,
                    IsPicklist: templateField.IsPicklist || (applicationField?.IsPicklist ?? false),
                    PicklistId: templateField.PicklistId ?? applicationField?.PicklistId,
                    Sensitive: applicationField?.Sensitive ?? false,
                    FieldControl: applicationField?.FieldControl,
                    TemplateKind: templateField.Kind,
                    ExistsInTemplate: true,
                    ExistsInApplication: applicationField is not null));
            }

            return results;
        }

        public async Task<List<CoreApplyField>> GetCoreApplyFields(CancellationToken cancellationToken = default)
        {
            var allMerged = await GetAllMergedApplyFields(cancellationToken);

            if (allMerged.Count == 0)
            {
                return [];
            }

            var templateCount = allMerged.Count;

            var allFieldEntries = allMerged
                .SelectMany(kvp => kvp.Value.Select(field => new
                {
                    TemplateName = kvp.Key,
                    Field = field
                }))
                .ToList();

            var grouped = allFieldEntries
                .GroupBy(x => x.Field.Name, StringComparer.OrdinalIgnoreCase);

            var results = new List<CoreApplyField>();

            foreach (var group in grouped)
            {
                var entries = group.ToList();
                var distinctTemplateCount = entries
                    .Select(x => x.TemplateName)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

                if (distinctTemplateCount != templateCount)
                {
                    continue;
                }

                var fields = entries
                    .Select(x => x.Field)
                    .ToList();

                var first = fields[0];

                var requiredCount = fields.Count(f => f.TemplateRequired);
                var creatableCount = fields.Count(f => f.Creatable);
                var canCreateCount = fields.Count(f => f.CanCreate);

                results.Add(new CoreApplyField(
                    Name: first.Name,
                    Label: first.Label,
                    Type: first.Type,
                    ExistsInAllTemplates: true,
                    TemplateCount: templateCount,
                    RequiredCount: requiredCount,
                    CreatableCount: creatableCount,
                    CanCreateCount: canCreateCount,
                    AlwaysRequired: requiredCount == templateCount,
                    EverRequired: requiredCount > 0,
                    AlwaysCreatable: creatableCount == templateCount,
                    EverCreatable: creatableCount > 0,
                    AlwaysCanCreate: canCreateCount == templateCount,
                    EverCanCreate: canCreateCount > 0,
                    IsPicklist: fields.All(f => f.IsPicklist),
                    PicklistId: fields.Select(f => f.PicklistId).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
                    Sensitive: fields.Any(f => f.Sensitive),
                    ApplicationInsertable: fields.All(f => f.ApplicationInsertable),
                    ApplicationUpdatable: fields.All(f => f.ApplicationUpdatable),
                    ApplicationUpsertable: fields.All(f => f.ApplicationUpsertable),
                    ApplicationViewable: fields.All(f => f.ApplicationViewable)
                ));
            }

            return results
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static (JsonReaderState State, int Leftover) ProcessChunk(ReadOnlySpan<byte> data, bool isFinalBlock, JsonReaderState state, HashSet<string> results)
        {
            var reader = new Utf8JsonReader(data, isFinalBlock, state);

            var objectStack = new List<ObjectContext>(32);
            bool expectingEntityName = false;

            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.StartObject:
                        objectStack.Add(new ObjectContext());
                        expectingEntityName = false;
                        break;

                    case JsonTokenType.EndObject:
                        if (objectStack.Count > 0)
                        {
                            objectStack.RemoveAt(objectStack.Count - 1);
                        }

                        expectingEntityName = false;
                        break;

                    case JsonTokenType.PropertyName:
                        if (objectStack.Count == 0)
                        {
                            expectingEntityName = false;
                            break;
                        }

                        var current = objectStack[^1];

                        if (reader.ValueTextEquals("__metadata"))
                        {
                            current.HasMetadata = true;
                            expectingEntityName = false;
                        }
                        else if (reader.ValueTextEquals("name"))
                        {
                            expectingEntityName = current.HasMetadata;
                        }
                        else
                        {
                            expectingEntityName = false;
                        }

                        break;

                    case JsonTokenType.String:
                        if (expectingEntityName && reader.ValueSpan.StartsWith(TemplatePrefix))
                        {
                            results.Add(reader.GetString()!);
                        }

                        expectingEntityName = false;
                        break;

                    default:
                        expectingEntityName = false;
                        break;
                }
            }

            return (reader.CurrentState, (int)(data.Length - reader.BytesConsumed));
        }

        private static string GetTemplateFieldsCacheKey(string templateEntityName, bool requiredOnly)
        {
            return $"HD:SuccessFactors:Metadata:TemplateFields:{templateEntityName}:requiredOnly={requiredOnly}";
        }

        private static void ProcessTemplatePropertyArray(JsonElement root, string propertyName, SapTemplateFieldKind kind, List<SapTemplateField> results)
        {
            if (!root.TryGetProperty(propertyName, out var container) ||
                container.ValueKind != JsonValueKind.Object ||
                !container.TryGetProperty("results", out var propertyList) ||
                propertyList.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var field in propertyList.EnumerateArray())
            {
                if (field.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var name = GetString(field, "name");
                var label = GetDefaultLabel(field, name);
                var required = GetBoolean(field, "required");
                var type = GetTypeName(field);
                var viewable = GetBoolean(field, "viewable");

                var isPicklist = IsPicklistField(field);
                var picklistId = GetNullableString(field, "picklistId") ?? GetNullableString(field, "picklistOptionId");

                if (isPicklist && string.IsNullOrWhiteSpace(picklistId))
                {
                    picklistId = "Check Data Dictionary";
                }

                results.Add(new SapTemplateField(
                    Name: name,
                    Label: label,
                    Required: required,
                    Type: type,
                    IsPicklist: isPicklist,
                    PicklistId: picklistId,
                    Viewable: viewable,
                    Kind: kind));
            }
        }

        private static void ProcessApplicationPropertyArray(JsonElement root, string propertyName, SapTemplateFieldKind kind, List<SapApplicationField> results)
        {
            if (!root.TryGetProperty(propertyName, out var container) ||
                container.ValueKind != JsonValueKind.Object ||
                !container.TryGetProperty("results", out var propertyList) ||
                propertyList.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var field in propertyList.EnumerateArray())
            {
                if (field.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var name = GetString(field, "name");
                var label = GetDefaultLabel(field, name);
                var required = GetBoolean(field, "required");
                var type = GetTypeName(field);

                var insertable = GetBoolean(field, "insertable");
                var updatable = GetBoolean(field, "updatable");
                var upsertable = GetBoolean(field, "upsertable");
                var viewable = GetBoolean(field, "viewable");
                var sensitive = GetBoolean(field, "sensitive");
                var fieldControl = GetNullableString(field, "fieldControl");

                var isPicklist = IsPicklistField(field);
                var picklistId = GetNullableString(field, "picklistOptionId") ?? GetNullableString(field, "picklistId");

                if (isPicklist && string.IsNullOrWhiteSpace(picklistId))
                {
                    picklistId = "Check Data Dictionary";
                }

                results.Add(new SapApplicationField(
                    Name: name,
                    Label: label,
                    Required: required,
                    Type: type,
                    IsPicklist: isPicklist,
                    PicklistId: picklistId,
                    Insertable: insertable,
                    Updatable: updatable,
                    Upsertable: upsertable,
                    Viewable: viewable,
                    Sensitive: sensitive,
                    FieldControl: fieldControl,
                    Kind: kind));
            }
        }

        private static bool GetBoolean(JsonElement element, string propertyName)
        {
            return element.TryGetProperty(propertyName, out var prop) &&
                   prop.ValueKind is JsonValueKind.True or JsonValueKind.False &&
                   prop.GetBoolean();
        }

        private static string? GetNullableString(JsonElement element, string propertyName)
        {
            if (!element.TryGetProperty(propertyName, out var prop))
            {
                return null;
            }

            return prop.ValueKind switch
            {
                JsonValueKind.String => prop.GetString(),
                JsonValueKind.Null => null,
                _ => null
            };
        }

        private static string GetString(JsonElement element, string propertyName, string fallback = "")
        {
            return GetNullableString(element, propertyName) ?? fallback;
        }

        private static string GetDefaultLabel(JsonElement field, string fallback)
        {
            if (field.TryGetProperty("label", out var labelObj) &&
                labelObj.ValueKind == JsonValueKind.Object &&
                labelObj.TryGetProperty("labels", out var labelsContainer) &&
                labelsContainer.ValueKind == JsonValueKind.Object &&
                labelsContainer.TryGetProperty("results", out var labelResults) &&
                labelResults.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in labelResults.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    if (item.TryGetProperty("key", out var keyProp) &&
                        keyProp.ValueKind == JsonValueKind.String &&
                        keyProp.GetString() == "default" &&
                        item.TryGetProperty("value", out var valueProp) &&
                        valueProp.ValueKind == JsonValueKind.String)
                    {
                        return valueProp.GetString() ?? fallback;
                    }
                }
            }

            return fallback;
        }

        private static string GetTypeName(JsonElement field)
        {
            if (field.TryGetProperty("type", out var typeObj) &&
                typeObj.ValueKind == JsonValueKind.Object &&
                typeObj.TryGetProperty("name", out var nameProp) &&
                nameProp.ValueKind == JsonValueKind.String)
            {
                return nameProp.GetString() ?? "string";
            }

            return "string";
        }

        private static bool IsPicklistField(JsonElement field)
        {
            if (field.TryGetProperty("toRole", out var toRole) &&
                toRole.ValueKind == JsonValueKind.Object &&
                toRole.TryGetProperty("EntitySet", out var entitySet) &&
                entitySet.ValueKind == JsonValueKind.String &&
                entitySet.ValueEquals("PicklistOption"))
            {
                return true;
            }

            if (field.TryGetProperty("relationship", out var relationship) &&
                relationship.ValueKind == JsonValueKind.Object &&
                relationship.TryGetProperty("end2", out var end2) &&
                end2.ValueKind == JsonValueKind.Object &&
                end2.TryGetProperty("EntitySet", out var relEntitySet) &&
                relEntitySet.ValueKind == JsonValueKind.String &&
                relEntitySet.ValueEquals("PicklistOption"))
            {
                return true;
            }

            return false;
        }

        private sealed class ObjectContext
        {
            public bool HasMetadata { get; set; }
        }
    }
}
