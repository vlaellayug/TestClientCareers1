using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.Beamery.Api.Models;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Events.Beamery
{
    /// <summary>
    /// Generates and persists event lookup data to disk for fast filtering on event listing pages.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This service is invoked during the import process to pre-compute lookup data from Beamery
    /// events, storing it as JSON files for rapid access by <see cref="BeameryEventsService"/>.
    /// </para>
    /// <para>
    /// Generated lookup files include:
    /// </para>
    /// <list type="bullet">
    ///   <item><description><c>eventsLocations.json</c> - Unique county/region names</description></item>
    ///   <item><description><c>eventsCountries.json</c> - Unique country names</description></item>
    ///   <item><description><c>eventsCountryLocation.json</c> - Country-to-locations mapping</description></item>
    ///   <item><description><c>eventsTypes.json</c> - Event types with display names</description></item>
    ///   <item><description><c>eventsDates.json</c> - Available event dates (month/year)</description></item>
    ///   <item><description><c>eventsCustomFields*.json</c> - Custom field options</description></item>
    /// </list>
    /// <para>
    /// Before regenerating lookups, existing files are backed up to a <c>Lookups_Previous</c>
    /// folder for recovery if needed.
    /// </para>
    /// </remarks>
    /// <seealso cref="NullEventLookupGenerationService"/>
    public class EventLookupGenerationService : IEventLookupGenerationService
    {
        private readonly IBeameryEventsService eventService;
        private readonly IImportHubClientService hubClientService;
        private readonly ILogger<EventLookupGenerationService> logger;
        private readonly IOptions<ImportConfig> importConfig;
        protected readonly IWebHostEnvironment webHostEnvironment;
        private readonly IShortStringHelper shortStringHelper;
        private string? lookupFolderPath;

        // Constants for file names
        public const string EventsLocationsFileName = "eventsLocations.json";
        public const string EventsCountriesFileName = "eventsCountries.json";
        public const string EventsCountryLocationFileName = "eventsCountryLocation.json";
        public const string EventsTypesFileName = "eventsTypes.json";
        public const string EventsDatesFileName = "eventsDates.json";
        public const string EventsCustomFieldsFileName = "eventsCustomFields.json";

        // Event type mappings
        private static readonly Dictionary<string, string> EventTypeMap = new()
        {
            { "openDay", "Open House" },
            { "campus", "Campus" },
            { "careerFair", "Career Fair" },
            { "conference", "Conference" },
            { "hackathon", "Hackathon" },
            { "meetup", "Meet Up" },
            { "networking", "Networking" },
            { "webinar", "Webinar" },
            { "other", "Other" }
        };

        protected virtual JsonSerializerOptions JsonOptions { get; set; } = new JsonSerializerOptions() { WriteIndented = true };

        public EventLookupGenerationService(IImportHubClientService hubClientService, IBeameryEventsService eventService, ILogger<EventLookupGenerationService> logger, IOptions<ImportConfig> importConfig, IWebHostEnvironment webHostEnvironment, IShortStringHelper shortStringHelper)
        {
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.eventService = eventService ?? throw new ArgumentNullException(nameof(eventService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.importConfig = importConfig ?? throw new ArgumentNullException(nameof(importConfig));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.shortStringHelper = shortStringHelper;
        }

        /// <summary>
        /// Generates all event lookup files from the current Beamery events.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This method orchestrates the complete lookup generation process:
        /// </para>
        /// <list type="number">
        ///   <item><description>Fetches up to 200 events from Beamery</description></item>
        ///   <item><description>Creates/clears the lookup folder (backing up existing files)</description></item>
        ///   <item><description>Processes locations, types, dates, and custom fields</description></item>
        ///   <item><description>Writes JSON files for each lookup category</description></item>
        /// </list>
        /// <para>
        /// Progress and errors are reported via <see cref="IImportHubClientService"/> for
        /// real-time dashboard updates.
        /// </para>
        /// </remarks>
        /// <param name="cancellationToken">Cancellation token for the operation.</param>
        public async Task GenerateEventLookups(CancellationToken cancellationToken)
        {
            var events = await eventService.GetAllEvents(limit: 200);

            if (events == null || events.AttractEventsList == null || events.AttractEventsList.Count == 0)
            {
                await hubClientService.SendAlertAsync(new AlertModel(AlertType.Danger, "The Beamery events list was null. This indicates an underlying problem with Events."), cancellationToken);
            }

            await hubClientService.SendAlertAsync(new AlertModel(AlertType.Info, "About to generate lookups from the Events collection..."), cancellationToken);

            string lookUpFolder = await CreateLookUpCacheFolder();

            // Process all lookups in parallel since they are independent operations
            await Task.WhenAll(
                ProcessEventLocations(lookUpFolder, events),
                ProcessEventTypes(lookUpFolder, events),
                ProcessEventDates(lookUpFolder, events),
                ProcessCustomFields(lookUpFolder)
            );
        }

        /// <summary>
        /// Processes event locations and generates location-related lookup files
        /// </summary>
        private async Task ProcessEventLocations(string lookUpFolder, AttractEvents? events)
        {
            var attractEventLocations = events?.AttractEventsList?.Where(x => x.Location?.GeoPoint != null)
                .Select(x => (x.Location?.County, x.Location?.Country))
                .Distinct()
                .OrderBy(x => x.County);

            if (attractEventLocations?.Any() ?? false)
            {
                var countryLocationMapping = BuildCountryLocationMapping(attractEventLocations);

                await WriteDictionaryAsJson(lookUpFolder, EventsLocationsFileName, attractEventLocations.DistinctBy(x => x.County).ToDictionary(x => $"{x.County}", x => $"{x.County}"));
                await WriteDictionaryAsJson(lookUpFolder, EventsCountriesFileName, attractEventLocations.DistinctBy(x => x.Country).ToDictionary(x => $"{x.Country}", x => $"{x.Country}"));
                await WriteDictionaryAsJson(lookUpFolder, EventsCountryLocationFileName, countryLocationMapping);
            }
        }

        /// <summary>
        /// Builds a dictionary mapping countries to their locations
        /// </summary>
        private static Dictionary<string, List<string>> BuildCountryLocationMapping(IEnumerable<(string? County, string? Country)> attractEventLocations)
        {
            var countryLocationMapping = new Dictionary<string, List<string>>();

            foreach (var (County, Country) in attractEventLocations)
            {
                // Creates a dictionary with country name as key and locations in that country as the value
                if (!string.IsNullOrEmpty(Country) && !string.IsNullOrEmpty(County))
                {
                    if (countryLocationMapping.TryGetValue(Country, out var list))
                    {
                        if (!list.Contains(County))
                        {
                            list.Add(County);
                        }
                    }
                    else
                    {
                        countryLocationMapping[Country] = new List<string> { County };
                    }
                }
            }

            return countryLocationMapping;
        }

        /// <summary>
        /// Processes event types and generates types lookup file
        /// </summary>
        private async Task ProcessEventTypes(string lookUpFolder, AttractEvents? events)
        {
            var attractEventTypes = events?.AttractEventsList?.Select(x => x.Type).Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x);
            var eventTypes = new List<KeyValuePair<string, string>>();

            foreach (var attractEventType in attractEventTypes?.WhereNotNull() ?? [])
            {
                if (EventTypeMap.TryGetValue(attractEventType, out var displayName))
                {
                    eventTypes.Add(new KeyValuePair<string, string>(displayName, attractEventType));
                }
            }

            await WriteDictionaryAsJson(lookUpFolder, EventsTypesFileName, eventTypes.ToDictionary(x => x.Key, y => y.Value));
        }

        /// <summary>
        /// Processes event dates and generates dates lookup file.
        /// </summary>
        /// <remarks>
        /// Extracts unique month/year combinations from event start dates and writes them as a lookup file.
        /// Uses invariant culture for date formatting to ensure consistent parsing across different server locales.
        /// </remarks>
        private async Task ProcessEventDates(string lookUpFolder, AttractEvents? events)
        {
            var attractStartDates = events?.AttractEventsList?
                .Where(s => s.Start != null && !string.IsNullOrEmpty(s.Start.Date) && !string.IsNullOrEmpty(s.Start.Timestamp))
                .Select(x => DateTime.TryParse(x.Start?.Timestamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) ? date : DateTime.Today)
                .OrderBy(x => x)
                .Distinct();

            // Use invariant culture for consistent formatting/parsing across different server locales
            var startDates = attractStartDates?
                .Select(x => new DateTime(x.Year, x.Month, 1)) // Normalize to first of month
                .Distinct()
                .ToList();

            await WriteListAsJsonAsync(lookUpFolder, EventsDatesFileName, startDates ?? []);
        }

        /// <summary>
        /// Processes custom fields and generates custom field lookup files
        /// </summary>
        private async Task ProcessCustomFields(string lookUpFolder)
        {
            var customFieldList = await eventService.GetCustomFields();

            if (customFieldList != null && customFieldList.CustomFields != null && customFieldList.CustomFields.Length != 0)
            {
                await WriteDictionaryAsJson(lookUpFolder, EventsCustomFieldsFileName, customFieldList.CustomFields.DistinctBy(x => x.Name).ToDictionary(x => x.Name ?? string.Empty, x => x.Id ?? string.Empty));

                foreach (var customField in customFieldList.CustomFields)
                {
                    if (customField.Options != null)
                    {
                        var dictionary = customField.Options.DistinctBy(x => x.Label).ToDictionary(x => x.Label ?? string.Empty, x => x.Id ?? string.Empty);
                        await WriteDictionaryAsJson(lookUpFolder, "eventsCustomFields" + customField.Name?.ToSafeFileName(shortStringHelper) + ".json", dictionary);
                    }
                }
            }
        }

        /// <summary>
        /// Method to create the cache folder, if not present, using the value in <see cref="ImportConfig.LookUpDirectory"/>
        /// If it's already been created it is just returned.
        /// If present, when first accessed, it deletes all the files in it first.
        /// </summary>
        /// <returns>A relative path</returns>
        private async Task<string> CreateLookUpCacheFolder()
        {
            if (lookupFolderPath == null)
            {
                var lookupFolder = webHostEnvironment.MapPathPhDataRoot(importConfig.Value.LookUpDirectory + "/events");

                if (!Directory.Exists(lookupFolder))
                {
                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Lookup folder doesn't exist - creating it at " + lookupFolder), logger);
                    Directory.CreateDirectory(lookupFolder);
                }
                else
                {
                    var di = new DirectoryInfo(lookupFolder);

                    if (di.Exists)
                    {
                        BackupLookups(lookupFolder); // keep a copy of previous lookups...

                        foreach (var file in di.GetFiles())
                        {
                            try
                            {
                                file.Delete();
                            }
                            catch (Exception ex)
                            {
                                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, "Error deleting existing look up file at " + file, exception: ex), logger);
                            }
                        }
                    }
                }

                lookupFolderPath = lookupFolder;
            }

            return lookupFolderPath;
        }


        /// <summary>
        /// Creates a backup copy of the current lookup files before regeneration.
        /// </summary>
        /// <param name="lookupFolderPath">The source lookup folder path.</param>
        private void BackupLookups(string lookupFolderPath)
        {
            var backupFolder = lookupFolderPath.Replace("Lookups", "Lookups_Previous");

            try
            {
                IOHelper.CopyDirectory(lookupFolderPath, backupFolder);
                logger.LogInformation("Backed up Lookups folder to {folder}", backupFolder);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating a backup copy of the lookups folder");
            }
        }

        /// <summary>
        /// Writes the passed in list as JSON to disk, using the given filename
        /// </summary>
        /// <param name="lookupFolderPath">The cache folder path</param>
        /// <param name="fileName">The filename</param>
        /// <param name="data">The list data to write</param>
        /// <typeparam name="T">The type of the list data</typeparam>
        /// <returns>An alert</returns>
        public async Task<AlertModel> WriteListAsJsonAsync<T>(string lookupFolderPath, string fileName, IEnumerable<T> data)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentNullException(nameof(fileName));
            }

            if (string.IsNullOrEmpty(lookupFolderPath))
            {
                throw new ArgumentNullException(nameof(lookupFolderPath));
            }

            data ??= Enumerable.Empty<T>();

            AlertModel alert;

            try
            {
                if (data.Any())
                {
                    var lookupsPath = Path.Combine(lookupFolderPath, fileName);
                    var json = JsonSerializer.Serialize(data, JsonOptions);
                    await IOHelper.WriteFileWithRetriesAsync(lookupsPath, json);
                    alert = new AlertModel(AlertType.Success, $"Written {data.Count()} entries to '{fileName}' as lookup disk cache.");
                }
                else
                {
                    alert = new AlertModel(AlertType.Warning, $"Not written {fileName} lookups as collection was empty.");
                }
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "IO Error writing JSON lookup file: {filename}", fileName);
                alert = new AlertModel(AlertType.Danger, $"IO Error writing JSON lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "IO Error writing JSON lookup file: {filename}", fileName);
                alert = new AlertModel(AlertType.Danger, $"IO Error creating JSON lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }

            await hubClientService.SendAlertAsync(alert);
            return alert;
        }

        /// <summary>
        /// Writes the a passed in dictionary as JSON to disk, using the given filename
        /// </summary>
        /// <param name="lookupFolderPath">The cache folder path</param>
        /// <param name="fileName">The filename</param>
        /// <param name="data">The dicionary data to write</param>
        /// <typeparam name="K">The dictionary key type</typeparam>
        /// <typeparam name="V">The dictionary value type</typeparam>
        /// <returns>An alert</returns>
        public async Task<AlertModel> WriteDictionaryAsJson<K, V>(string lookupFolderPath, string fileName, Dictionary<K, V> data) where K : notnull
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentNullException(nameof(fileName));
            }

            if (string.IsNullOrEmpty(lookupFolderPath))
            {
                throw new ArgumentNullException(nameof(lookupFolderPath));
            }

            data ??= new Dictionary<K, V>();

            AlertModel alert;

            try
            {
                if (data.Count > 0)
                {
                    var lookupsPath = Path.Combine(lookupFolderPath, fileName);
                    var json = JsonSerializer.Serialize(data, JsonOptions);
                    await IOHelper.WriteFileWithRetriesAsync(lookupsPath, json);
                    alert = new AlertModel(AlertType.Success, $"Written {data.Count} entries to '{fileName}' as lookup disk cache.");
                }
                else
                {
                    alert = new AlertModel(AlertType.Warning, $"Not written {fileName} mapped lookups as the collection was empty");
                }
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "IO Error writing JSON lookup file: {filename}", fileName);
                alert = new AlertModel(AlertType.Danger, $"IO Error writing JSON lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "IO Error writing JSON lookup file: {filename}", fileName);
                alert = new AlertModel(AlertType.Danger, $"IO Error creating JSON lookup file: {fileName}. Error was: {ex.Message}", exception: ex);
            }

            await hubClientService.SendAlertAsync(alert);
            return alert;
        }
    }
}
