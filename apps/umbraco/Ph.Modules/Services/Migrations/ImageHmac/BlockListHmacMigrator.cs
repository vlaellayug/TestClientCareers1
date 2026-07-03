using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Services.Migrations.ImageHmac
{
    /// <summary>
    /// Processes Block List content to add HMAC tokens to image URLs within targeted rich text properties.
    /// </summary>
    public sealed class BlockListHmacMigrator
    {
        private readonly IContentService _contentService;
        private readonly IContentTypeService _contentTypeService;
        private readonly IMediaService _mediaService;
        private readonly ImageHmacGenerator _hmacGenerator;
        private readonly ILogger<BlockListHmacMigrator> _logger;

        private const string ContentBlocksAlias = BasePackage.Core.PhConstants.Content.ContentBlocks;

        /// <summary>
        /// These are the block types and their corresponding property aliases that we want to target for HMAC migration.
        /// </summary>
        private readonly Dictionary<string, string> _targetBlockAliases = new()
        {
            { "blogTextBlock", BasePackage.Core.PhConstants.Content.IntroText },
            { "blockRichText", BasePackage.Core.PhConstants.Content.IntroText },
            { "blockIntro", BasePackage.Core.PhConstants.Content.IntroText },
            { "blogTextWithImageBlock", BasePackage.Core.PhConstants.Content.IntroText  }
        };

        public BlockListHmacMigrator(IContentService contentService, IContentTypeService contentTypeService, IMediaService mediaService, ImageHmacGenerator hmacGenerator, ILogger<BlockListHmacMigrator> logger)
        {
            _contentService = contentService;
            _contentTypeService = contentTypeService;
            _mediaService = mediaService;
            _hmacGenerator = hmacGenerator;
            _logger = logger;
        }

        /// <summary>
        /// Finds all content types with the 'contentBlocks' property and migrates their content if they contain images needing HMAC tokens.
        /// Used by the Migration Component.
        /// </summary>
        public void MigrateAll()
        {
            _logger.LogInformation("HMAC Migration: Starting batch migration...");

            var relevantContentTypes = _contentTypeService.GetAll()
                .Where(x => x.PropertyTypeExists(ContentBlocksAlias))
                .ToList();

            if (relevantContentTypes.Count == 0)
            {
                _logger.LogInformation("HMAC Migration: No content types found with property '{alias}'.", ContentBlocksAlias);
                return;
            }

            int totalProcessed = 0;
            int totalUpdated = 0;

            foreach (var contentType in relevantContentTypes)
            {
                int pageIndex = 0;
                int pageSize = 100;

                _logger.LogInformation("HMAC Migration: Processing type '{type}'...", contentType.Alias);

                while (true)
                {
                    // Pass null for IQuery<IContent> to get all
                    var contentItems = _contentService.GetPagedOfType(contentType.Id, pageIndex, pageSize, out long totalRecords, null!);

                    foreach (var content in contentItems)
                    {
                        var report = ProcessContent(content, dryRun: false);
                        if (report.Saved) totalUpdated++;
                        totalProcessed++;
                    }

                    pageIndex++;
                    if ((pageIndex * pageSize) >= totalRecords) break;
                }
            }

            _logger.LogInformation("HMAC Migration: Complete. Processed {processed} nodes, Updated {updated} nodes.", totalProcessed, totalUpdated);
        }

        /// <summary>
        /// Processes a specific node by ID with the option for dry run testing.
        /// </summary>
        public MigrationReport ProcessNode(int contentId, bool dryRun = true)
        {
            var content = _contentService.GetById(contentId);
            if (content == null)
            {
                _logger.LogWarning("Node {contentId} not found.", contentId);
                return new MigrationReport { NodeId = contentId };
            }
            return ProcessContent(content, dryRun);
        }

        /// <summary>
        /// Shared logic that safely parses, repairs, and updates the content.
        /// </summary>
        private MigrationReport ProcessContent(IContent content, bool dryRun)
        {
            var report = new MigrationReport { NodeId = content.Id, NodeName = content.Name ?? string.Empty, IsDryRun = dryRun };

            if (!content.HasProperty(ContentBlocksAlias)) return report;

            var property = content.Properties[ContentBlocksAlias];
            if (property == null) return report;

            var targetGuids = GetTargetGuidMap();
            bool nodeRequiresSaving = false;

            // SAFETY FLAG: If this becomes true, we abort saving this specific node entirely.
            bool nodeEncounteredCriticalError = false;

            foreach (var propertyValue in property.Values)
            {
                // If we already hit an error on a previous culture/variant, stop processing this node.
                if (nodeEncounteredCriticalError) break;

                var culture = propertyValue.Culture;
                var segment = propertyValue.Segment;

                var rawJson = propertyValue.EditedValue as string;

                if (string.IsNullOrWhiteSpace(rawJson)) continue;

                try
                {
                    var blockListObj = JsonConvert.DeserializeObject<JObject>(rawJson);

                    // STRICT CHECK: Ensure the JSON structure is exactly what we expect
                    if (blockListObj == null || !blockListObj.ContainsKey("contentData")) continue;
                    if (blockListObj["contentData"] is not JArray contentData) continue;

                    bool cultureHasChanges = false;

                    foreach (var block in contentData)
                    {
                        if (block["contentTypeKey"] == null || !Guid.TryParse(block["contentTypeKey"]?.ToString(), out Guid blockKey))
                            continue;

                        if (targetGuids.TryGetValue(blockKey, out var aliasInfo))
                        {
                            var propertyAlias = aliasInfo.PropertyAlias;

                            // SAFETY: Check if the block actually has the property
                            if (block[propertyAlias] == null) continue;

                            var rawPropertyData = block[propertyAlias]; // Current state in memory

                            string htmlToProcess = string.Empty;
                            bool isStringifiedJson = false;
                            bool isJsonObject = false;
                            bool isPlainString = false;
                            JObject? innerJsonObj = null;

                            // 1. DETERMINE TYPE SAFELY
                            if (rawPropertyData?.Type == JTokenType.String)
                            {
                                var strValue = rawPropertyData.ToString();
                                if (strValue.TrimStart().StartsWith('{'))
                                {
                                    try
                                    {
                                        innerJsonObj = JsonConvert.DeserializeObject<JObject>(strValue);
                                        if (innerJsonObj != null && innerJsonObj.ContainsKey("markup"))
                                        {
                                            htmlToProcess = innerJsonObj["markup"]?.ToString() ?? string.Empty;
                                            isStringifiedJson = true;
                                        }
                                    }
                                    catch
                                    {
                                        htmlToProcess = strValue;
                                        isPlainString = true;
                                    }
                                }
                                else
                                {
                                    htmlToProcess = strValue;
                                    isPlainString = true;
                                }
                            }
                            else if (rawPropertyData?.Type == JTokenType.Object)
                            {
                                innerJsonObj = rawPropertyData as JObject;
                                if (innerJsonObj != null && innerJsonObj.ContainsKey("markup"))
                                {
                                    htmlToProcess = innerJsonObj["markup"]?.ToString() ?? string.Empty;
                                    isJsonObject = true;
                                }
                            }

                            // 2. PROCESS
                            if (!string.IsNullOrWhiteSpace(htmlToProcess))
                            {
                                var (HasChanges, NewHtml, Changes) = ProcessHtml(htmlToProcess, aliasInfo.BlockAlias, propertyAlias);

                                if (HasChanges)
                                {
                                    // 3. VALIDATE: The "Check before you wreck" step
                                    if (!ValidateHtmlForJson(NewHtml))
                                    {
                                        _logger.LogError("SAFETY ABORT: Generated HTML for Node {id} (Culture: {culture}) contained invalid characters. Aborting node update.", content.Id, culture);
                                        nodeEncounteredCriticalError = true;
                                        break; // Break out of block loop
                                    }

                                    foreach (var change in Changes)
                                    {
                                        if (!string.IsNullOrEmpty(culture)) change.PropertyAlias += $" ({culture})";
                                    }
                                    report.Changes.AddRange(Changes);

                                    if (!dryRun)
                                    {
                                        try
                                        {
                                            // 4. APPLY UPDATE
                                            if (isStringifiedJson && innerJsonObj != null)
                                            {
                                                innerJsonObj["markup"] = NewHtml;
                                                block[propertyAlias] = JsonConvert.SerializeObject(innerJsonObj, Formatting.None);
                                            }
                                            else if (isJsonObject && innerJsonObj != null)
                                            {
                                                innerJsonObj["markup"] = NewHtml;
                                            }
                                            else if (isPlainString)
                                            {
                                                block[propertyAlias] = NewHtml;
                                            }

                                            cultureHasChanges = true;
                                        }
                                        catch (Exception ex)
                                        {
                                            _logger.LogError(ex, "SAFETY ABORT: Error applying update to in-memory object for Node {id}. Aborting node update.", content.Id);
                                            nodeEncounteredCriticalError = true;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }

                    // If a critical error happened inside the block loop, stop processing this culture
                    if (nodeEncounteredCriticalError) break;

                    if (cultureHasChanges && !dryRun)
                    {
                        var updatedJson = JsonConvert.SerializeObject(blockListObj, Formatting.None);

                        // SAFETY: Final validation that the JSON we are about to save is valid
                        if (string.IsNullOrWhiteSpace(updatedJson) || !updatedJson.StartsWith('{'))
                        {
                            _logger.LogError("SAFETY ABORT: Final JSON serialization failed for Node {id}. Aborting.", content.Id);
                            nodeEncounteredCriticalError = true;
                            break;
                        }

                        content.SetValue(ContentBlocksAlias, updatedJson, culture: culture, segment: segment);
                        nodeRequiresSaving = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SAFETY ABORT: Unexpected exception processing Node {id} {culture}.", content.Id, culture);
                    nodeEncounteredCriticalError = true;
                    break;
                }
            }

            // FINAL SAFETY GATE
            // Only save if we have changes, we are not in dry run, AND NO ERRORS occurred.
            if (nodeRequiresSaving && !dryRun && !nodeEncounteredCriticalError)
            {
                try
                {
                    _contentService.Save(content);
                    report.Saved = true;
                    _logger.LogInformation("Updated HMAC tokens for Node {contentId}", content.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "CRITICAL: Database Save failed for Node {contentId}", content.Id);
                    report.Saved = false;
                }
            }
            else if (nodeEncounteredCriticalError)
            {
                _logger.LogWarning("Skipped saving Node {contentId} due to safety errors.", content.Id);
                report.Saved = false;
                report.Changes.Clear(); // Clear changes from report so we don't think it succeeded
            }

            return report;
        }

        private static bool ValidateHtmlForJson(string html)
        {
            try
            {
                // Test if this string can be successfully serialized and deserialized
                var testObj = new { markup = html };
                var json = JsonConvert.SerializeObject(testObj);
                var obj = JsonConvert.DeserializeObject<JObject>(json);
                return obj?["markup"]?.ToString() == html;
            }
            catch
            {
                return false;
            }
        }

        private (bool HasChanges, string NewHtml, List<ImageChange> Changes) ProcessHtml(string html, string blockAlias, string propertyAlias)
        {
            var changes = new List<ImageChange>();
            var doc = new HtmlDocument
            {
                // Force settings
                OptionWriteEmptyNodes = true
            };

            // Wrap in a dummy root. 
            // This forces HAP to treat it as a proper tree, ensuring deep nodes inside <figure> are found.
            string wrappedHtml = $"<div id='hmac-wrapper'>{html}</div>";
            doc.LoadHtml(wrappedHtml);

            // Use Descendants instead of XPath. 
            // This is more robust for fragments and case-insensitive (finds <img> and <IMG>).
            var imageNodes = doc.DocumentNode.Descendants("img").ToList();

            if (imageNodes.Count == 0) return (false, html, changes);

            bool htmlModified = false;

            foreach (var img in imageNodes)
            {
                var rawSrc = img.GetAttributeValue("src", string.Empty);
                var udiString = img.GetAttributeValue("data-udi", string.Empty);

                if (string.IsNullOrWhiteSpace(rawSrc)) continue;

                // Cleanup quotes/backslashes
                var cleanSrc = rawSrc.TrimStart('"', '\\').TrimEnd('"', '\\');
                var cleanUdi = udiString.TrimStart('"', '\\').TrimEnd('"', '\\');

                var src = HtmlEntity.DeEntitize(cleanSrc);

                // Repair Logic
                if (src.StartsWith('?'))
                {
                    if (UdiParser.TryParse(cleanUdi, out var udi))
                    {
                        var guidString = udi.ToString().Split('/').Last();
                        if (Guid.TryParse(guidString, out var guid))
                        {
                            var media = _mediaService.GetById(guid);
                            if (media != null)
                            {
                                var mediaPath = media.GetValue<string>("umbracoFile");

                                if (!string.IsNullOrEmpty(mediaPath) && mediaPath.TrimStart().StartsWith('{'))
                                {
                                    try
                                    {
                                        var cropData = JsonConvert.DeserializeObject<JObject>(mediaPath);
                                        mediaPath = cropData?["src"]?.ToString();
                                    }
                                    catch { }
                                }

                                if (!string.IsNullOrEmpty(mediaPath))
                                {
                                    src = mediaPath + src;
                                }
                            }
                        }
                    }
                }

                if (ImageHmacGenerator.HasHmac(src)) continue;

                var newSrc = _hmacGenerator.AddHmac(src);

                // Check if the Generator refused to sign it
                if (src == newSrc)
                {
                    _logger.LogWarning("HMAC Generator returned unchanged URL for: {src}", src);
                }

                if (cleanSrc != newSrc && src != newSrc)
                {
                    changes.Add(new ImageChange
                    {
                        BlockTypeAlias = blockAlias,
                        PropertyAlias = propertyAlias,
                        OldSrc = rawSrc,
                        NewSrc = newSrc
                    });

                    img.SetAttributeValue("src", newSrc);
                    htmlModified = true;
                }
            }

            // Unwrap the HTML before returning
            var rootNode = doc.GetElementbyId("hmac-wrapper");
            return (htmlModified, rootNode.InnerHtml, changes);
        }

        private Dictionary<Guid, (string BlockAlias, string PropertyAlias)> GetTargetGuidMap()
        {
            var map = new Dictionary<Guid, (string, string)>();
            foreach (var target in _targetBlockAliases)
            {
                var contentType = _contentTypeService.Get(target.Key);
                if (contentType != null)
                {
                    map.TryAdd(contentType.Key, (target.Key, target.Value));
                }
            }
            return map;
        }
    }
}