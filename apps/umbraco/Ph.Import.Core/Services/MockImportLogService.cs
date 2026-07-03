using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Mock service for generating random log entries for testing
    /// </summary>
    public class MockImportLogService : IImportLogService
    {
        private readonly IOptions<ImportConfig> config;

        public MockImportLogService(IOptions<ImportConfig> config)
        {
            this.config = config;
        }

        public ImportLogEntry ConvertResponse(ImportResponse response)
        {
            return ImportLogEntry.CreateFromResponse(response);
        }

        public Task<int> DeleteLogsOlderThan(int days)
        {
            return Task.FromResult(0);
        }

        public async Task<ImportLogEntry?> GetById(int id)
        {
            var logs = await GetLogsList();

            var found = logs.FirstOrDefault(x => x.Id == id);

            if (found == null)
            {
                return null;
            }

            return ConvertFrom(found);
        }

        public async Task<ImportLogEntry?> GetLastEntry(bool? successful)
        {
            var logs = (await GetLogsList()).OrderByDescending(x => x.DateStarted);

            ImportLogEntryList? entry;

            if (successful.HasValue)
            {
                entry = logs.FirstOrDefault(x => x.Success == successful.Value);
            }
            else
            {
                entry = logs.FirstOrDefault();
            }

            if (entry == null)
            {
                return null;
            }

            return ConvertFrom(entry);
        }

        /// <summary>
        /// Creates a mocked randomly generated list of log entries
        /// </summary>
        /// <returns></returns>
        public Task<List<ImportLogEntryList>> GetLogsList()
        {
            List<ImportLogEntryList> entries = new();

            DateTime start = DateTime.Now.Date.AddDays(-config.Value.MaxLogRetentionDays);

            int id = 0;

            for (int d = 0; d < config.Value.MaxLogRetentionDays; d++)
            {
                DateTime currentDate = start.AddDays(d);

                for (int t = 0; t < 24; t++)
                {
                    DateTime dateStarted = currentDate.AddHours(t);

                    bool success = Random.Shared.Next(0, 10) < 9;
                    bool force = Random.Shared.Next(0, 10) == 0;

                    ImportLogEntryList entry = new()
                    {
                        Id = id++, // Ensures unique ID (assuming MaxLogRetentionDays < 100)
                        DateStarted = dateStarted,
                        Success = success,
                        DateFinished = dateStarted.AddSeconds(Random.Shared.Next(5, 120)),
                        CreatedCount = Random.Shared.Next(0, 100),
                        DeletedCount = Random.Shared.Next(0, 10),
                        UpdateCount = Random.Shared.Next(0, 30),
                        Errors = success ? 0 : Random.Shared.Next(1, 10),
                        Warnings = Random.Shared.Next(0, 10),
                        Force = force,
                        User = (Random.Shared.Next(0, 10) == 0 || force) ? "bed@happydance.love" : null
                    };

                    entries.Add(entry);
                }
            }

            return Task.FromResult(entries);
        }


        public async Task<Dictionary<DateTime, ImportLogEntryList[]>> GetLogsListGroupedByDate()
        {
            var logs = await GetLogsList();

            var grouped = logs.GroupBy(l => l.DateStarted.Date);

            return grouped.ToDictionary(group => group.Key, group => group.OrderByDescending(x => x.DateStarted).ToArray());
        }

        public Task LogEntry(ImportLogEntry logEntry)
        {
            return Task.CompletedTask;
        }

        public Task<DateTime?> GetLastFullRefreshAtAsync() => Task.FromResult<DateTime?>(null);

        private static ImportLogEntry ConvertFrom(ImportLogEntryList found)
        {
            int size = Random.Shared.Next(10, 80);

            List<AlertModel> alerts = new(size);

            for (int i = 0; i < Random.Shared.Next(10, 80); i++)
            {
                alerts.Add(GenerateRandomAlertModel());
            }

            var json = JsonSerializer.Serialize(alerts);

            return new()
            {
                Id = found.Id,
                CreatedCount = found.CreatedCount,
                DeletedCount = found.DeletedCount,
                Force = found.Force,
                User = found.User,
                DateFinished = found.DateFinished,
                DateStarted = found.DateStarted,
                Errors = found.Errors,
                Success = found.Success,
                UpdateCount = found.UpdateCount,
                Warnings = found.Warnings,
                MessagesJson = json
            };
        }

        private static AlertModel GenerateRandomAlertModel()
        {
            AlertModel alert = new();

            var rnd = Random.Shared.Next(0, 30);

            if (rnd == 0)
            {
                alert.AlertType = AlertType.Danger;
            }
            else if (rnd > 25)
            {
                alert.AlertType = AlertType.Warning;
            }
            else if (rnd == 1)
            {
                alert.AlertType |= AlertType.Success;
            }
            else
            {
                alert.AlertType = AlertType.Info;
            }

            alert.Message = GenerateRandomSentence();

            return alert;
        }

        private static string GenerateRandomWords(int numberOfWords, int minWordLength = 3, int maxWordLength = 10)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

            var words = Enumerable.Range(1, numberOfWords)
                .Select(_ =>
                {
                    int wordLength = Random.Shared.Next(minWordLength, maxWordLength + 1);
                    return new string(Enumerable.Range(1, wordLength)
                        .Select(__ => chars[Random.Shared.Next(chars.Length)])
                        .ToArray());
                });

            return string.Join(' ', words);
        }

        private static string GenerateRandomSentence()
        {
            return GenerateRandomWords(Random.Shared.Next(6, 20));
        }
    }
}
