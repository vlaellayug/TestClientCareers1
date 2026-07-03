using Microsoft.Extensions.Logging;
using Ph.Cognition.Translation.Models;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Ph.Cognition.Translation.Services
{
    /// <summary>
    /// Service to translate Umbraco dictionary items and get related data
    /// </summary>
    public sealed class DictionaryTranslationService : IDictionaryTranslationService
    {
        private readonly MicrosoftTranslationService translationService;
        private readonly ILocalizationService localizationService;
        private readonly ILogger<DictionaryTranslationService> logger;
        private readonly IPhHubClientService hubClient;
        private readonly DictionaryCsvParser csvParser = new();
        private IEnumerable<ILanguage>? _languages;

        public DictionaryTranslationService(ILocalizationService localizationService, MicrosoftTranslationService translationService, ILogger<DictionaryTranslationService> logger, IPhHubClientService hubClient)
        {
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.translationService = translationService ?? throw new ArgumentNullException(nameof(translationService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClient = hubClient ?? throw new ArgumentNullException(nameof(hubClient));
        }

        /// <summary>
        /// Gets all dictionary items from Umbraco
        /// </summary>
        public IEnumerable<IDictionaryItem> GetAllDictionaryItems()
        {
            var rootDictionary = localizationService.GetRootDictionaryItems();
            return rootDictionary.Concat(rootDictionary.SelectMany(r => localizationService.GetDictionaryItemDescendants(r.Key)));
        }

        /// <summary>
        /// Gets all configured languages from Umbraco
        /// </summary>
        public IEnumerable<ILanguage> GetAllLanguages()
        {
            _languages ??= localizationService.GetAllLanguages().ToList();

            return _languages;
        }

        /// <summary>
        /// Performs the translation and outputs to signalR
        /// </summary>
        /// <param name="fromCulture">The culture to translate from</param>
        /// <param name="overwrite">Whether to overwrite existing values</param>
        /// <returns>A response object</returns>
        public async Task<DictionaryTranslationResponse> TranslateDictionary(string? fromCulture = null, bool overwrite = false, CancellationToken cancellationToken = default)
        {
            var response = new DictionaryTranslationResponse();
            await hubClient.SendInfoAlertAsync("Translating...", cancellationToken);
            ILanguage? fromLanguage = null;

            var languages = GetAllLanguages();

            if (!string.IsNullOrEmpty(fromCulture))
            {
                fromLanguage = languages.FirstOrDefault(x => x.IsoCode.InvariantEquals(fromCulture));
            }

            fromLanguage ??= languages.First(x => x.IsDefault);

            var dictionaryItems = GetAllDictionaryItems();

            response.DictionaryCount = dictionaryItems.Count();

            foreach (var entry in dictionaryItems)
            {
                foreach (var lang in languages)
                {
                    var translation = entry.Translations.FirstOrDefault(x => x.LanguageIsoCode == lang.IsoCode);
                    var fromTranslation = entry.Translations.FirstOrDefault(x => x.LanguageIsoCode == fromLanguage.IsoCode);

                    if (fromTranslation != null && !string.IsNullOrEmpty(fromTranslation.Value) && lang.CultureInfo != null)
                    {
                        if (translation == null || string.IsNullOrEmpty(translation.Value) || overwrite)
                        {
                            string? translatedText = await TranslateDictionaryItem(fromTranslation.Value, lang.CultureInfo.Name, fromLanguage.CultureInfo?.Name ?? string.Empty, hubClient, response, cancellationToken);

                            if (!string.IsNullOrEmpty(translatedText))
                            {
                                try
                                {
                                    localizationService.AddOrUpdateDictionaryValue(entry, lang, translatedText);
                                    localizationService.Save(entry);
                                    await hubClient.SendInfoAlertAsync($"{lang.CultureInfo.Name}: {fromTranslation.Value}' => '{translatedText}", cancellationToken);
                                }
                                catch (Exception ex)
                                {
                                    logger.LogError(ex, "Error translating {Name}: {Value}", lang.CultureInfo.Name, fromTranslation.Value);
                                    await hubClient.SendErrorAlertAsync($"Error translating {lang.CultureInfo.Name}: {fromTranslation.Value}", cancellationToken: cancellationToken);
                                    response.ErrorCount++;
                                }
                            }
                        }
                    }
                }
            }

            return response;
        }

        private async Task<string?> TranslateDictionaryItem(string fromText, string to, string? from, IPhHubClientService hubClient, DictionaryTranslationResponse response, CancellationToken cancellationToken)
        {
            var result = await translationService.TranslateAsync(fromText, to, from: from, cancellationToken: cancellationToken);

            if (result.Success)
            {
                response.TranslationCount++;
                return result.Model.First().Translations.First().Text;
            }
            else
            {
                await hubClient.SendErrorAlertAsync(result.ErrorMessage ?? result.ErrorModel?.Message ?? $"Error Translating {fromText} to {to}", cancellationToken: cancellationToken);
                response.ErrorCount++;
            }

            return null;
        }

        /// <summary>
        /// Parses and validates a dictionary import CSV without writing anything to the database.
        /// </summary>
        /// <summary>
        /// Row count above which the preview streams progress feedback. Smaller files validate
        /// near-instantly, so progress alerts would only flicker.
        /// </summary>
        private const int PreviewProgressThreshold = 200;

        public async Task<DictionaryImportPreviewResponse> PreviewImportAsync(Stream csvStream, bool overwrite = false, CancellationToken cancellationToken = default)
        {
            var response = new DictionaryImportPreviewResponse();
            var parsed = csvParser.Parse(csvStream);

            if (!parsed.IsValid)
            {
                response.IsValid = false;
                response.ValidationMessage = parsed.ValidationMessage;
                return response;
            }

            response.IsValid = true;

            var languages = GetAllLanguages().ToList();
            ResolveCultures(parsed.CultureColumns, languages, response.MatchedCultures, response.UnmatchedCultures);

            var existingKeys = BuildExistingItemKeySet();

            // Track names we would create in this run so duplicate rows in the file are caught.
            var plannedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int total = parsed.Rows.Count;
            bool reportProgress = total >= PreviewProgressThreshold;

            // Send progress for roughly 20 evenly-spaced updates so big files stay readable.
            int step = reportProgress ? Math.Max(1, total / 20) : 0;

            if (reportProgress)
            {
                await hubClient.SendInfoAlertAsync($"Validating {total} rows...", cancellationToken);
            }

            int index = 0;
            foreach (var row in parsed.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = ClassifyRow(row, response.MatchedCultures, existingKeys, plannedKeys, overwrite);

                if (result.Status == DictionaryImportStatus.Add)
                {
                    plannedKeys.Add(row.ItemName.Trim());
                }

                response.Items.Add(result);
                index++;

                if (reportProgress && (index % step == 0 || index == total))
                {
                    string label = string.IsNullOrEmpty(result.ItemName) ? $"line {row.SourceLine}" : result.ItemName;
                    await hubClient.SendInfoAlertAsync($"Validated {index}/{total}: {label}", cancellationToken);
                }
            }

            return response;
        }

        /// <summary>
        /// Imports dictionary items from a CSV stream, creating parents as needed and continuing on per-row errors.
        /// </summary>
        public async Task<DictionaryImportResult> RunImportAsync(Stream csvStream, bool overwrite = false, CancellationToken cancellationToken = default)
        {
            var result = new DictionaryImportResult();
            var parsed = csvParser.Parse(csvStream);

            if (!parsed.IsValid)
            {
                result.IsValid = false;
                result.ValidationMessage = parsed.ValidationMessage;
                return result;
            }

            result.IsValid = true;
            await hubClient.SendInfoAlertAsync("Importing dictionary items...", cancellationToken);

            var languages = GetAllLanguages().ToList();
            var matchedCultures = new List<string>();
            var unmatchedCultures = new List<string>();
            ResolveCultures(parsed.CultureColumns, languages, matchedCultures, unmatchedCultures);

            // Map normalised culture code -> ILanguage for value writes.
            var languageByCulture = new Dictionary<string, ILanguage>(StringComparer.OrdinalIgnoreCase);
            foreach (var lang in languages)
            {
                languageByCulture[DictionaryCsvParser.NormaliseCulture(lang.IsoCode)] = lang;
            }

            var existingKeys = BuildExistingItemKeySet();
            var plannedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Classify every row first so we know which rows are genuine adds.
            var addableRows = new List<DictionaryImportRow>();
            foreach (var row in parsed.Rows)
            {
                var classification = ClassifyRow(row, matchedCultures, existingKeys, plannedKeys, overwrite);

                switch (classification.Status)
                {
                    case DictionaryImportStatus.Add:
                        plannedKeys.Add(row.ItemName.Trim());
                        addableRows.Add(row);
                        break;
                    case DictionaryImportStatus.Error:
                        result.ErrorCount++;
                        result.Errors.Add(new DictionaryImportError
                        {
                            SourceLine = row.SourceLine,
                            ItemName = row.ItemName,
                            Message = classification.Message
                        });
                        break;
                    default:
                        result.SkippedCount++;
                        break;
                }
            }

            // First pass: ensure every required parent exists (deduped case-insensitively on the expanded key).
            var parentItemsByKey = new Dictionary<string, IDictionaryItem>(StringComparer.OrdinalIgnoreCase);
            var requiredParents = addableRows
                .Select(r => DictionaryCsvParser.ExpandParentKey(r.ParentDictionary))
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var parentKey in requiredParents)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var parent = FindExistingItem(parentKey);
                if (parent == null)
                {
                    try
                    {
                        parent = localizationService.CreateDictionaryItemWithIdentity(parentKey, parentId: null);
                        result.ParentsCreatedCount++;
                        existingKeys.Add(parentKey.Trim());
                        await hubClient.SendInfoAlertAsync($"Created parent: {parentKey}", cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error creating parent dictionary item {ParentKey}", parentKey);
                        await hubClient.SendErrorAlertAsync($"Error creating parent: {parentKey}", ex, cancellationToken);
                    }
                }

                if (parent != null)
                {
                    parentItemsByKey[parentKey] = parent;
                }
            }

            // Second pass: create the items and set their translations.
            foreach (var row in addableRows)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string itemName = row.ItemName.Trim();
                string parentKey = DictionaryCsvParser.ExpandParentKey(row.ParentDictionary);

                try
                {
                    Guid? parentId = null;
                    if (!string.IsNullOrWhiteSpace(parentKey) && parentItemsByKey.TryGetValue(parentKey, out var parentItem))
                    {
                        parentId = parentItem.Key;
                    }

                    var item = FindExistingItem(itemName);
                    if (item == null)
                    {
                        item = localizationService.CreateDictionaryItemWithIdentity(itemName, parentId);
                        existingKeys.Add(itemName);
                    }

                    foreach (var culture in matchedCultures)
                    {
                        if (row.Translations.TryGetValue(culture, out var value) && !string.IsNullOrWhiteSpace(value)
                            && languageByCulture.TryGetValue(culture, out var language))
                        {
                            localizationService.AddOrUpdateDictionaryValue(item, language, value);
                        }
                    }

                    localizationService.Save(item);
                    result.AddedCount++;
                    await hubClient.SendInfoAlertAsync($"Added: {itemName}", cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error importing dictionary item {ItemName} (line {Line})", itemName, row.SourceLine);
                    await hubClient.SendErrorAlertAsync($"Error importing {itemName}: {ex.Message}", ex, cancellationToken);
                    result.ErrorCount++;
                    result.Errors.Add(new DictionaryImportError
                    {
                        SourceLine = row.SourceLine,
                        ItemName = itemName,
                        Message = ex.Message
                    });
                }
            }

            await hubClient.SendSuccessAlertAsync(result.Message, cancellationToken);
            return result;
        }

        /// <summary>
        /// Matches the header culture columns against configured Umbraco languages (case-insensitive, normalised).
        /// </summary>
        private void ResolveCultures(IEnumerable<string> cultureColumns, IEnumerable<ILanguage> languages, IList<string> matched, IList<string> unmatched)
        {
            var configured = new HashSet<string>(languages.Select(l => DictionaryCsvParser.NormaliseCulture(l.IsoCode)), StringComparer.OrdinalIgnoreCase);

            foreach (var culture in cultureColumns)
            {
                if (configured.Contains(culture))
                {
                    matched.Add(culture);
                }
                else
                {
                    unmatched.Add(culture);
                }
            }
        }

        /// <summary>
        /// Builds a case-insensitive set of all existing dictionary item keys (trimmed).
        /// </summary>
        private HashSet<string> BuildExistingItemKeySet()
        {
            return new HashSet<string>(
                GetAllDictionaryItems()
                    .Select(i => i.ItemKey?.Trim() ?? string.Empty)
                    .Where(k => k.Length > 0),
                StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Finds an existing dictionary item by its textual key, case-insensitively and trimmed.
        /// </summary>
        private IDictionaryItem? FindExistingItem(string itemKey)
        {
            string target = (itemKey ?? string.Empty).Trim();
            return GetAllDictionaryItems()
                .FirstOrDefault(i => (i.ItemKey ?? string.Empty).Trim().InvariantEquals(target));
        }

        /// <summary>
        /// Classifies a single parsed row into an import outcome (used by both preview and run).
        /// </summary>
        private static DictionaryImportItemResult ClassifyRow(DictionaryImportRow row, IList<string> matchedCultures, HashSet<string> existingKeys, HashSet<string> plannedKeys, bool overwrite)
        {
            string itemName = row.ItemName.Trim();
            string parentKey = DictionaryCsvParser.ExpandParentKey(row.ParentDictionary);

            var result = new DictionaryImportItemResult
            {
                SourceLine = row.SourceLine,
                ItemName = itemName,
                ParentKey = parentKey
            };

            if (!row.Action.Equals(DictionaryCsvParser.AddAction, StringComparison.OrdinalIgnoreCase))
            {
                result.Status = DictionaryImportStatus.SkippedAction;
                result.Message = string.IsNullOrEmpty(row.Action)
                    ? "No action specified."
                    : $"Action '{row.Action}' is ignored.";
                return result;
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                result.Status = DictionaryImportStatus.Error;
                result.Message = $"Missing item_name (line {row.SourceLine}, key '{row.Key}').";
                return result;
            }

            var populatedCultures = matchedCultures
                .Where(c => row.Translations.TryGetValue(c, out var v) && !string.IsNullOrWhiteSpace(v))
                .ToList();

            if (populatedCultures.Count == 0)
            {
                result.Status = DictionaryImportStatus.SkippedIncomplete;
                result.Message = "No translation values for any configured language.";
                return result;
            }

            foreach (var culture in populatedCultures)
            {
                result.Cultures.Add(culture);
            }

            // Duplicate within the same file.
            if (plannedKeys.Contains(itemName))
            {
                result.Status = DictionaryImportStatus.SkippedExists;
                result.Message = "Duplicate item_name within the file.";
                return result;
            }

            if (existingKeys.Contains(itemName) && !overwrite)
            {
                result.Status = DictionaryImportStatus.SkippedExists;
                result.Message = "An item with this name already exists.";
                return result;
            }

            result.Status = DictionaryImportStatus.Add;
            result.Message = existingKeys.Contains(itemName)
                ? "Existing item will be overwritten."
                : "Will be created.";
            return result;
        }
    }
}
