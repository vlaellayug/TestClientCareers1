using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Helpers;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Rertrieves picklist options from SuccessFactors.
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/picklist?locale=en-US&q=picklist
    /// </remarks>
    public sealed class PickListService : SapRestServiceBase, ISuccessFactorsPickListService
    {
        private readonly IWebHostEnvironment webHostEnvironment;

        public PickListService(SuccessFactorsRestClient restClient, IOptions<SuccessFactorsConfig> config, ILogger<PickListService> logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment)
            : base(restClient, config, hubClientService, logger)
        {
            this.webHostEnvironment = webHostEnvironment;
        }

        /// <summary>
        /// Gets all picklist options for the given endpoint using the given query parameters.
        /// </summary>
        /// <typeparam name="TResponse">The response wrapper class</typeparam>
        /// <typeparam name="TItem">The item to return as a list</typeparam>
        /// <param name="endpoint">The OData endpoint</param>
        /// <param name="query">The OData query parameters</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A list of TItem entities</returns>
        public Task<List<TItem>> GetAllPickListOptionsAsync<TResponse, TItem>(string endpoint, Dictionary<string, StringValues> query, CancellationToken cancellationToken = default)
            where TResponse : class, ISapODataResponse<TItem>
        {
            return GetAllPagesAsync<TResponse, TItem>(endpoint, query, cancellationToken);
        }

        /// <summary>
        /// Gets all list options from a pick list
        /// </summary>
        /// <param name="listId">The list identifier</param>
        /// <param name="status">The option status - defaults to ACTIVE</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The options with labels</returns>
        /// <exception cref="ArgumentNullException">Thrown if no list ID passed</exception>
        public async Task<List<PicklistOption>> GetAllListOptionsAsync(string listId, string status = "ACTIVE", CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(listId)) throw new ArgumentNullException(nameof(listId), "You must supply a list ID");

            if (webHostEnvironment.IsDevelopment())
            {
                await hubClientService.SendInfoAlertAsync($"Fetching all values from List '{listId}'...", cancellationToken);
            }

            var query = new Dictionary<string, StringValues>
            {
                // Filter: Get active options for the 'state' picklist
                { "$filter", $"picklist/picklistId eq '{listId}' and status eq '{status}'" },
        
                // Expand: Get the labels (localized names)
                { "$expand", "picklistLabels" },
        
                // Select: optimize payload size
                { "$select", "id,externalCode,picklistLabels/id,picklistLabels/label,picklistLabels/locale" },

                // Page Size: explicitly request larger pages
                { "customPageSize", MaxPageSize.ToString() }
            };

            // Call the generic base method
            // TResponse = PicklistOptionResponse (The wrapper)
            // TItem = PicklistStateOption (The actual state object with labels)
            var options = await GetAllPagesAsync<PicklistOptionResponse, PicklistOption>("PicklistOption", query, cancellationToken);

            if (webHostEnvironment.IsDevelopment())
            {
                await hubClientService.SendSuccessAlertAsync($"Retrieved {options.Count} items from list '{listId}'", cancellationToken);
            }

            return options;
        }

        /// <summary>
        /// Gets all list labels for a given list ID eg. 'employType' and a given locale eg. 'en_US'
        /// Fallas back to en_US if target locale isn't found.
        /// </summary>
        /// <param name="listId">The list ID eg. employType or state</param>
        /// <param name="locale">The locale eg. en_US - uses default <see cref="Defaults.Locale"/> if left empty</param>
        /// <param name="keyType">What value from the JSON to use as the key - defaults to Id</param>
        /// <param name="orderBy">Optional order by value</param>
        /// <param name="status">The optional status - defaults to ACTIVE</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A dictionary with ID as key and the localised label as the value</returns>
        public async Task<Dictionary<string, string>> GetAllListOptionsLookupForLocaleAsync(string listId, string? locale = null, PicklistValueType keyType = PicklistValueType.Id, PickListOrderByType orderBy = PickListOrderByType.Default, string status = "ACTIVE", CancellationToken cancellationToken = default)
        {
            var targetLocale = LocaleHelper.NormaliseLocale(locale, config.Defaults.DefaultLocale);

            var allOptions = await GetAllListOptionsAsync(listId, status, cancellationToken);

            // Local Helper
            string? GetKey(PicklistOption opt) => keyType switch
            {
                PicklistValueType.Id => opt.Id,
                PicklistValueType.ExternalCode => opt.ExternalCode,
                PicklistValueType.Label => GetBestLabel(opt, targetLocale, config.Defaults.DefaultLocale),
                _ => opt.Id
            };

            // Projection: Calculate Key and Label ONCE so we can sort by them efficiently
            // This creates an intermediary list of anonymous objects
            var preparedItems = allOptions
                .Select(opt => new
                {
                    Key = GetKey(opt),
                    Label = GetBestLabel(opt, targetLocale, config.Defaults.DefaultLocale),
                    opt.SortOrder
                })
                .Where(x => !string.IsNullOrEmpty(x.Key)); // Filter invalid keys early

            // Sorting: Apply the sort logic to the projected list
            var sortedItems = orderBy switch
            {
                PickListOrderByType.AlphaLabel => preparedItems.OrderBy(x => x.Label, StringComparer.CurrentCultureIgnoreCase),
                _ => preparedItems.OrderBy(x => x.SortOrder).ThenBy(x => x.Label)
            };

            // Build Dictionary
            var lookup = new Dictionary<string, string>();

            foreach (var item in sortedItems)
            {
                lookup.TryAdd(item.Key!, item.Label);
            }

            return lookup;
        }

        public async Task<List<PicklistLabel>> GetPicklistLabelsAsync(string listId, string locale, string status = "ACTIVE", string? parentExternalCode = null, string? parentId = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(listId)) throw new ArgumentNullException(nameof(listId));
            if (string.IsNullOrWhiteSpace(locale)) throw new ArgumentNullException(nameof(locale));

            var targetLocale = LocaleHelper.NormaliseLocale(locale, config.Defaults.DefaultLocale);

            if (webHostEnvironment.IsDevelopment())
            {
                await hubClientService.SendInfoAlertAsync($"Fetching PicklistLabel for list '{listId}' locale '{targetLocale}'...", cancellationToken);
            }

            // Build: locale eq 'en_US' and picklistOption/picklist/picklistId eq 'state' and picklistOption/status eq 'ACTIVE' ...
            var filter = ODataFilter.And(
                ODataFilter.Eq("locale", ODataFilter.Str(targetLocale)),
                ODataFilter.Eq("picklistOption/picklist/picklistId", ODataFilter.Str(listId)),
                ODataFilter.Eq("picklistOption/status", ODataFilter.Str(status)),
                string.IsNullOrWhiteSpace(parentExternalCode)
                    ? ""
                    : ODataFilter.Eq("picklistOption/parentPicklistOption/externalCode", ODataFilter.Str(parentExternalCode)),
                string.IsNullOrWhiteSpace(parentId)
                    ? ""
                    : ODataFilter.Eq("picklistOption/parentPicklistOption/id", ODataFilter.Str(parentId))
            );

            var query = new Dictionary<string, StringValues>
            {
                { "$filter", filter },
                { "$expand", "picklistOption" },
                // include picklistOption fields we actually use
                { "$select",
                    "id,locale,label,picklistOption/id,picklistOption/externalCode,picklistOption/sortOrder"
                },

                { "customPageSize", MaxPageSize.ToString() }
            };

            var labelsTask = await GetAllPagesAsync<PicklistLabelResponse, PicklistLabel>("PicklistLabel", query, cancellationToken);

            if (webHostEnvironment.IsDevelopment())
            {
                await hubClientService.SendSuccessAlertAsync($"Retrieved {labelsTask.Count} picklist labels for '{listId}' ({targetLocale}).", cancellationToken);
            }

            return labelsTask;
        }

        public Task<PicklistOption?> GetPicklistOptionByIdAsync(string optionId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(optionId))
            {
                throw new ArgumentNullException(nameof(optionId));
            }

            var query = new Dictionary<string, StringValues>
            {
                ["$select"] = "id,externalCode,sortOrder"
            };

            return GetByKeyAsync<PicklistOption>("PicklistOption", optionId.Trim(), query, cancellationToken);
        }

        public async Task<Dictionary<string, string>> GetPicklistLookupAsync(string listId, string locale, PicklistValueType keyType = PicklistValueType.ExternalCode, string status = "ACTIVE", string? parentExternalCode = null, string? parentId = null, CancellationToken cancellationToken = default)
        {
            var labels = await GetPicklistLabelsAsync(listId, locale, status, parentExternalCode, parentId, cancellationToken);

            // Sort: use picklistOption/sortOrder when available; fallback to label
            var ordered = labels
                .OrderBy(l => l.PicklistOption?.SortOrder ?? int.MaxValue)
                .ThenBy(l => l.Label);

            string? KeyFor(PicklistLabel l) => keyType switch
            {
                PicklistValueType.Id => l.PicklistOption?.Id ?? l.Id,
                PicklistValueType.ExternalCode => l.PicklistOption?.ExternalCode,
                PicklistValueType.Label => l.Label,
                _ => l.PicklistOption?.ExternalCode
            };

            var dict = new Dictionary<string, string>();
            foreach (var l in ordered)
            {
                var key = KeyFor(l);
                if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrEmpty(l.Label))
                    dict.TryAdd(key, l.Label);
            }

            return dict;
        }

        public async Task<string?> ResolveCountryExternalCodeByLabelAsync(string countryLabel, string locale, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(countryLabel))
                throw new ArgumentNullException(nameof(countryLabel));

            var targetLocale = LocaleHelper.NormaliseLocale(locale, config.Defaults.DefaultLocale);
            var safeLabel = ODataFilter.Str(countryLabel.Trim().ToLowerInvariant());

            // We query PicklistLabel rows for picklistId == 'country', matching label & locale,
            // expanding picklistOption so we can read externalCode.
            var filter = ODataFilter.And(
                ODataFilter.Eq("locale", ODataFilter.Str(targetLocale)),
                ODataFilter.Eq("picklistOption/picklist/picklistId", ODataFilter.Str("country")),
                ODataFilter.Eq("picklistOption/status", ODataFilter.Str("ACTIVE")),
                ODataFilter.Eq("tolower(label)", safeLabel)
            );

            var query = new Dictionary<string, StringValues>
            {
                ["$filter"] = filter,
                ["$expand"] = "picklistOption",
                ["$select"] = "id,locale,label,picklistOption/externalCode,picklistOption/id",
                ["$top"] = "50"
            };

            var matches = await GetFirstPageAsync<PicklistLabel>("PicklistLabel", query, cancellationToken);

            // Prefer exact label match already, but if multiple exist, just pick first deterministic one.
            return matches
                .Where(m => m.PicklistOption?.ExternalCode != null)
                .OrderBy(m => m.PicklistOption!.ExternalCode, StringComparer.Ordinal)
                .Select(m => m.PicklistOption!.ExternalCode!)
                .FirstOrDefault();
        }

        public async Task<ResponseWrapper<SapODataResponse<Country>>> GetCountriesAsync(string locale = DefaultValues.Locale, CancellationToken cancellationToken = default)
        {
            var query = new Dictionary<string, StringValues>
            {
                ["$filter"] = "status eq 'A'",
                ["$select"] = $"code,twoCharCountryCode,externalName_defaultValue,externalName_{locale}"
            };

            var countries = await this.restClient.Get<SapODataResponse<Country>>("Country", queryParameters: query, cancellationToken: cancellationToken);

            return countries;
        }

        /// <summary>
        /// Retrieves all picklists and returns a summary containing the ID and the count of options.
        /// </summary>
        /// <param name="onlyActive">Only retrieves active</param>
        public async Task<List<PicklistSummary>> GetAllPicklistCountsAsync(bool onlyActive = true, CancellationToken cancellationToken = default)
        {
            var query = new Dictionary<string, StringValues>
            {
                // We expand picklistOptions so we can count them
                { "$expand", "picklistOptions" },
                // Only select the ID of the options to keep the JSON payload small
                { "$select", "picklistId,picklistOptions/id" },
                { "customPageSize", MaxPageSize.ToString() }
            };

            if (onlyActive)
            {
                query.Add("$filter", "picklistOptions/status eq 'ACTIVE'");
            }

            // 1. Fetch all pages of the Picklist entity
            var picklists = await GetAllPagesAsync<PicklistResponse, Picklist>("Picklist", query, cancellationToken);

            // 2. Project into our summary model
            var summary = picklists
                .Where(p => !string.IsNullOrEmpty(p.PicklistId))
                .Select(p => new PicklistSummary(
                    p.PicklistId!,
                    p.PicklistOptions?.Results?.Count ?? 0
                ))
                .OrderBy(p => p.PicklistId)
                .ToList();

            return summary;
        }

        internal static string GetBestLabel(PicklistOption option, string targetLocale, string defaultLocale)
        {
            if (option.PicklistLabels?.Results == null || option.PicklistLabels.Results.Count == 0)
            {
                return option.ExternalCode ?? string.Empty;
            }

            var labels = option.PicklistLabels.Results;
            var normalisedDefault = LocaleHelper.NormaliseLocale(defaultLocale);

            // 1. Try Exact Match (e.g. "en_GB")
            var match = labels.FirstOrDefault(l => l.Locale != null && l.Locale.Equals(targetLocale, StringComparison.OrdinalIgnoreCase));

            // 2. Try "Language Only" match (e.g. user passed "en", match an "en_*" label).
            // Within the language, prefer the configured default locale's variant so a request for
            // "en" resolves to the site default (e.g. "en_GB") rather than whichever "en_*" SAP
            // happens to return first (often "en_US").
            if (match == null)
            {
                var languageCode = targetLocale.Split('_')[0]; // Get "en" from "en_GB"

                match = string.IsNullOrEmpty(normalisedDefault) || !normalisedDefault.StartsWith(languageCode, StringComparison.OrdinalIgnoreCase)
                    ? null
                    : labels.FirstOrDefault(l => l.Locale != null && l.Locale.Equals(normalisedDefault, StringComparison.OrdinalIgnoreCase));

                match ??= labels.FirstOrDefault(l => l.Locale != null && l.Locale.StartsWith(languageCode, StringComparison.OrdinalIgnoreCase));
            }

            // 3. Last Resort: fall back to the configured default locale (e.g. "en_GB"), not the
            // hardcoded SuccessFactors standard. An unsupported locale such as "es" matches nothing
            // above, so without this it would silently resolve to en_US instead of the site default.
            match ??= labels.FirstOrDefault(l => l.Locale != null && l.Locale.Equals(normalisedDefault, StringComparison.OrdinalIgnoreCase));

            // 4. Absolute last resort: the SuccessFactors standard default, in case the configured
            // default locale also has no label for this option.
            match ??= labels.FirstOrDefault(l => l.Locale != null && l.Locale.Equals(DefaultValues.Locale, StringComparison.OrdinalIgnoreCase));

            return match?.Label ?? option.ExternalCode ?? string.Empty;
        }
    }
}
