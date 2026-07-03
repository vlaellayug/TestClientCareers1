using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Models;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Used to generate lookups from the "raw" Workday job group rather than from the Azure Index. This is useful because the Azure index ma
    /// </summary>
    public class WorkdayRawLookupGenerationService : LookupDiskCacheServiceBase, IRawLookupGenerationService<WorkdayJobGroup>
    {
        public WorkdayRawLookupGenerationService(IOptions<ImportConfig> importConfigOptions, ILogger<WorkdayRawLookupGenerationService> logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, AppCaches appCaches)
            : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches)
        {
        }

        public async Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<WorkdayJobGroup> newContent, CancellationToken cancellationToken = default)
        {
            var groups = newContent?.ToList() ?? [];

            if (groups.Count == 0)
            {
                return [new AlertModel(AlertType.Warning, "No Workday job groups were provided so no raw lookups were generated.")];
            }

            await hubClientService.SendInfoAlertAsync($"Generating RAW Workday lookups from {groups.Count} job groups...", cancellationToken);

            // -------- Helpers --------

            static string SafeLang(string lang)
            {
                if (string.IsNullOrWhiteSpace(lang)) return "unknown";
                // safe for filenames and consistent
                return lang.Trim()
                    .Replace('-', '_')
                    .Replace(' ', '_')
                    .Replace('/', '_');
            }

            static string? FieldLabel(WorkdayField? f)
            {
                if (f is null) return null;
                // Description already falls back to Value
                return string.IsNullOrWhiteSpace(f.Description) ? null : f.Description.Trim();
            }

            static void AddFieldLookup(Dictionary<string, string> dict, WorkdayField? f)
            {
                if (f is null) return;

                var id = f.KeyId;

                if (string.IsNullOrWhiteSpace(id)) return;

                var label = FieldLabel(f);
                if (string.IsNullOrWhiteSpace(label)) return;

                // Keep first (stable)
                dict.TryAdd(id, label);
            }

            static Dictionary<string, string> OrderStringDict(Dictionary<string, string> dict)
            {
                return dict
                    .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.OrdinalIgnoreCase);
            }

            // Hierarchy helper (code/id to set of codes/ids)
            static void AddToMapping(Dictionary<string, HashSet<string>> mapping, string? key, string? value)
            {
                if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
                    return;

                if (!mapping.TryGetValue(key, out var set))
                {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    mapping[key] = set;
                }

                set.Add(value);
            }

            // -------- Per-language lookups --------
            // language -> (lookupName -> (id -> label))
            var perLang = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>(StringComparer.OrdinalIgnoreCase);

            Dictionary<string, Dictionary<string, string>> EnsureLang(string lang)
            {
                if (!perLang.TryGetValue(lang, out var langLookups))
                {
                    langLookups = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
                    perLang[lang] = langLookups;
                }
                return langLookups;
            }

            Dictionary<string, string> EnsureLookup(Dictionary<string, Dictionary<string, string>> langLookups, string name)
            {
                if (!langLookups.TryGetValue(name, out var dict))
                {
                    dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    langLookups[name] = dict;
                }
                return dict;
            }

            // -------- Language-independent hierarchical mappings --------
            var countryRegion = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var countryLocation = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            var regionLocation = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            // Also keep a global (non-language) country/region label map if you want:
            // - country codes already imply a label can be derived elsewhere; but you *do* have Country string.
            // These are NOT language-specific based on your WorkdayLocation model.
            var countryLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var regionLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // -------- Collect everything in one pass --------
            foreach (var group in groups)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (group is null) continue;

                foreach (var (langKey, job) in group.Jobs)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (job is null) continue;

                    var lang = SafeLang(langKey);
                    var langLookups = EnsureLang(lang);

                    // Choose the WorkdayField-backed lookups you care about
                    AddFieldLookup(EnsureLookup(langLookups, "workerTypes"), job.WorkerType);
                    AddFieldLookup(EnsureLookup(langLookups, "remoteTypes"), job.RemoteType);
                    AddFieldLookup(EnsureLookup(langLookups, "timeTypes"), job.TimeType);
                    AddFieldLookup(EnsureLookup(langLookups, "contractTypes"), job.ContractType);
                    AddFieldLookup(EnsureLookup(langLookups, "shifts"), job.ShiftReference);
                    AddFieldLookup(EnsureLookup(langLookups, "jobProfiles"), job.JobProfile);
                    AddFieldLookup(EnsureLookup(langLookups, "supervisoryOrgs"), job.SupervisoryOrgReference);

                    // Job family / group (NOT WorkdayField in your model)
                    // These *might* not be translated; but if Workday returns localized text per language upstream,
                    // this will still work.
                    if (job.JobFamilyGroup is not null && !string.IsNullOrWhiteSpace(job.JobFamilyGroup.KeyId))
                    {
                        EnsureLookup(langLookups, "jobFamilyGroups")
                            .TryAdd(job.JobFamilyGroup.KeyId, job.JobFamilyGroup.Description);
                    }

                    if (job.JobFamily is not null && !string.IsNullOrWhiteSpace(job.JobFamily.KeyId))
                    {
                        EnsureLookup(langLookups, "jobFamilies")
                            .TryAdd(job.JobFamily.KeyId, job.JobFamily.Description);
                    }

                    // Locations (hierarchies are language-independent; labels are per-language only if you have per-language names)
                    // Your WorkdayLocation uses string Country/Region/City. No per-language variants here,
                    // BUT the *location set* may still come from the job translations.
                    // We'll:
                    // - build country/region/locId hierarchies from WorkdayLocation
                    // - build a per-language dictionary of locationId -> "City, Region, Country" label (same text for all langs with current model)
                    var locationLabels = EnsureLookup(langLookups, "locations"); // locationId -> label

                    foreach (var loc in job.Locations ?? [])
                    {
                        if (loc is null) continue;
                        if (string.IsNullOrWhiteSpace(loc.Id)) continue;

                        // Label keyed by stable location id
                        var label = BuildLocationLabel(loc);
                        if (!string.IsNullOrWhiteSpace(label))
                        {
                            locationLabels.TryAdd(loc.Id, label);
                        }

                        // Hierarchies keyed by codes and location id
                        AddToMapping(countryLocation, loc.CountryCode, loc.Id);
                        AddToMapping(regionLocation, loc.RegionCode, loc.Id);
                        AddToMapping(countryRegion, loc.CountryCode, loc.RegionCode);

                        // Optional non-language labels for country/region codes (best-effort)
                        if (!string.IsNullOrWhiteSpace(loc.CountryCode) && !string.IsNullOrWhiteSpace(loc.Country))
                            countryLabels.TryAdd(loc.CountryCode, loc.Country);

                        if (!string.IsNullOrWhiteSpace(loc.RegionCode) && !string.IsNullOrWhiteSpace(loc.Region))
                            regionLabels.TryAdd(loc.RegionCode, loc.Region);
                    }
                }
            }

            static string BuildLocationLabel(WorkdayLocation loc)
            {
                // Build a single string users can show in a UI:
                // City, Region, Country (codes are optional)
                var parts = new List<string>(3);

                if (!string.IsNullOrWhiteSpace(loc.City)) parts.Add(loc.City!.Trim());
                if (!string.IsNullOrWhiteSpace(loc.Region)) parts.Add(loc.Region!.Trim());
                if (!string.IsNullOrWhiteSpace(loc.Country)) parts.Add(loc.Country!.Trim());

                if (parts.Count > 0) return string.Join(", ", parts);

                // fallback to Workday location name
                return string.IsNullOrWhiteSpace(loc.Name) ? loc.Id : loc.Name;
            }

            // -------- Write JSON files --------
            var alerts = new List<AlertModel>();
            var folder = await CreateLookUpCacheFolder(cancellationToken);

            var tasks = new List<Task<AlertModel>>();

            // Write per-language lookup dictionaries:
            foreach (var (lang, lookups) in perLang)
            {
                cancellationToken.ThrowIfCancellationRequested();

                foreach (var (lookupName, dict) in lookups)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var fileName = $"{lang}_{lookupName}.json";
                    tasks.Add(WriteDictionaryAsJson(folder, fileName, OrderStringDict(dict), cancellationToken));
                }
            }

            // Write hierarchy maps (language-independent)
            tasks.Add(WriteDictionaryAsJson(folder, "country_region.json", countryRegion.ToOrderedDictionary(), cancellationToken));
            tasks.Add(WriteDictionaryAsJson(folder, "country_location.json", countryLocation.ToOrderedDictionary(), cancellationToken));
            tasks.Add(WriteDictionaryAsJson(folder, "region_location.json", regionLocation.ToOrderedDictionary(), cancellationToken));

            // Optional labels for codes (useful to display filter groups by code)
            tasks.Add(WriteDictionaryAsJson(folder, "country_labels.json", OrderStringDict(countryLabels), cancellationToken));
            tasks.Add(WriteDictionaryAsJson(folder, "region_labels.json", OrderStringDict(regionLabels), cancellationToken));

            var wrote = await Task.WhenAll(tasks);
            alerts.AddRange(wrote);

            // Clear in-memory lookup cache (same idea as existing lookup service)
            ClearLookupMemoryCache();

            return alerts;
        }
    }
}
