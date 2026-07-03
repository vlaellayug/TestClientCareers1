using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Spatial;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Models;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Maps content from job models (fetched from Workday) to Azure Search content models of <see cref="AzureJob"/>
    /// </summary>
    public sealed class WorkdayContentMapperService : AzureContentMapperBase<AzureJob, WorkdayJobGroup>
    {
        private readonly IHtmlCleaner htmlCleaner;
        private readonly WorkdayConfig workdayConfig;

        public WorkdayContentMapperService(
            IUrlGenerator<AzureJob> urlGenerator,
            IValidIdentifierService validIdentifierService,
            IHtmlCleaner htmlCleaner,
            IOptions<WorkdayConfig> workdayConfig)
                : base(urlGenerator, validIdentifierService)
        {
            this.htmlCleaner = htmlCleaner;
            this.workdayConfig = workdayConfig.Value;
        }

        /// <summary>
        /// Updates the content from the passed <see cref="WorkdayJobGroup"/> model
        /// </summary>
        /// <param name="jobGroup">The job group data that contains jobs for each configured language</param>
        /// <param name="content">The Azure content to update</param>
        /// <param name="alerts">Any alerts you wish to add to</param>
        public override Task UpdateContentWithAsync(AzureJob content, WorkdayJobGroup jobGroup, List<AlertModel> alerts)
        {
            ArgumentNullException.ThrowIfNull(jobGroup);
            ArgumentNullException.ThrowIfNull(content);

            if (jobGroup.Jobs.Count == 0)
            {
                alerts.Add(new AlertModel(AlertType.Danger, $"The workday job group {jobGroup.Id} ({jobGroup.Reference}) has no jobs"));
                return Task.CompletedTask;
            }

            var primaryJobEntry = GetPrimaryJobEntry(jobGroup);
            var job = primaryJobEntry.Value;

            string cleanedDescription = htmlCleaner.CleanHtml(job.Description);

            content.Reference = job.Reference;
            content.Title = job.Title.Trim();
            content.DisplayDate = job.StartDate ?? DateTime.Today;
            content.Description = cleanedDescription;
            content.AdditionalText = job.AdditionalDescription;
            content.Summary = !string.IsNullOrWhiteSpace(job.Summary)
                ? job.Summary
                : SummaryHelper.GetSummaryFromHtmlAsPlainText(cleanedDescription, 400).ToString();
            content.ContractType = job.EmployeeType?.Description;
            content.Company = job.CompanyAssignmentReference?.Description;
            content.WorkPattern = job.RemoteType?.Description;
            content.ExperienceLevel = job.WorkerType?.Description;
            content.EmploymentType = job.TimeType?.Description;
            content.Division = job.BusinessUnitAssignmentReference?.Description;
            content.Locations = MapJobLocationsFor(job);
            content.PrimaryLocationPoint = content.Locations.FirstOrDefault()?.LocationPoint;
            content.Salary = MapSalaryFor(job);
            content.ApplicationUrl = job.ApplicationUrl;

            // In Workday's structure, JobFamilyGroup is the top-level grouping (Teams) and JobFamily
            // sits beneath it (SubTeams). If no JobFamilyGroup exists, JobFamily is promoted to Teams instead.
            if (!string.IsNullOrEmpty(job.JobFamilyGroup?.Description) && !string.IsNullOrEmpty(job.JobFamily?.Description))
            {
                content.Teams = [new AzureJobTeam { Name = job.JobFamilyGroup.Description, SubTeam = job.JobFamily.Description }];
            }
            else if (!string.IsNullOrEmpty(job.JobFamilyGroup?.Description))
            {
                content.Teams = [new AzureJobTeam { Name = job.JobFamilyGroup.Description }];
            }
            else if (!string.IsNullOrEmpty(job.JobFamily?.Description))
            {
                // Fallback: promote JobFamily to top-level if no JobFamilyGroup exists
                content.Teams = [new AzureJobTeam { Name = job.JobFamily.Description }];
            }

            var localizedFields = new List<AzureJobLocalizedField>();

            // Process the other language versions for searchable suffixed fields and lookup-backed display fields.
            // Each suffixed field carries a language-specific analyzer so search-time stemming is correct. Lookup
            // fields live in LocalizedFields so the schema does not grow per culture.
            foreach (var entry in jobGroup.Jobs)
            {
                var languageCode = NormalizeLanguageCode(entry.Key);
                var jobEntry = entry.Value;

                if (string.Equals(languageCode, GetLanguageRoot(workdayConfig.DefaultLanguageCode), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string currentJobCleanedDescription = htmlCleaner.CleanHtml(jobEntry.Description);

                switch (languageCode)
                {
                    case "es":
                        content.Title_Es = jobEntry.Title ?? content.Title;
                        content.Description_Es = currentJobCleanedDescription ?? content.Description;
                        AddLocalizedField(localizedFields, nameof(AzureJob.ContractType), languageCode, jobEntry.EmployeeType?.Description);
                        AddLocalizedField(localizedFields, nameof(AzureJob.EmploymentType), languageCode, jobEntry.TimeType?.Description);
                        AddLocalizedField(localizedFields, nameof(AzureJob.WorkPattern), languageCode, jobEntry.RemoteType?.Description);
                        AddLocalizedField(localizedFields, nameof(AzureJob.Division), languageCode, jobEntry.BusinessUnitAssignmentReference?.Description);
                        ApplyTeamLocalizations(content.Teams, jobEntry, languageCode);
                        ApplyLocationLocalizations(content.Locations, jobEntry, languageCode);
                        break;
                }
            }

            content.LocalizedFields = localizedFields.ToArray();

            // Keep the search text broad, while preserving the supplementary description text.
            content.AdditionalText = $"{job.AdditionalDescription} {string.Join(", ", content.Teams.Select(t => t.ToString()))} {job.Reference} {content.PrimaryLocation} {content.WorkPattern} {content.EmploymentType} {content.Division} {job.SupervisoryOrgReference?.Description}".Trim();

            // Map Questionnaires for ALL languages
            content.QuestionsRaw = GetQuestionnaireJsonMap(jobGroup);

            // Base class logic
            base.UpdateContentWithAsync(content, jobGroup, alerts);

            return Task.CompletedTask;
        }

        private static void AddLocalizedField(List<AzureJobLocalizedField> fields, string field, string culture, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            fields.Add(new AzureJobLocalizedField
            {
                Field = field,
                Culture = culture,
                Value = value
            });
        }

        private static string NormalizeLanguageCode(string languageCode)
        {
            return languageCode.Trim()
                .Replace('_', '-')
                .Split('-', StringSplitOptions.RemoveEmptyEntries)[0]
                .ToLowerInvariant();
        }

        private static void ApplyTeamLocalizations(AzureJobTeam[] teams, WorkdayJob job, string culture)
        {
            if (teams.Length == 0)
            {
                return;
            }

            var teamName = job.JobFamilyGroup?.Description;
            var subTeamName = job.JobFamily?.Description;

            if (string.IsNullOrWhiteSpace(teamName) && string.IsNullOrWhiteSpace(subTeamName))
            {
                return;
            }

            teams[0].Localizations =
            [
                ..teams[0].Localizations.Where(x => !string.Equals(x.Culture, culture, StringComparison.OrdinalIgnoreCase)),
                new AzureJobTeamLocalization
                {
                    Culture = culture,
                    Name = !string.IsNullOrWhiteSpace(teamName) ? teamName : null,
                    SubTeam = !string.IsNullOrWhiteSpace(subTeamName) ? subTeamName : null
                }
            ];
        }

        private static void ApplyLocationLocalizations(AzureJobLocation[] locations, WorkdayJob job, string culture)
        {
            if (locations.Length == 0 || job.Locations.Count == 0)
            {
                return;
            }

            for (var i = 0; i < locations.Length; i++)
            {
                var source = FindMatchingLocation(job.Locations, locations[i], i);
                if (source is null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(source.City) &&
                    string.IsNullOrWhiteSpace(source.Region) &&
                    string.IsNullOrWhiteSpace(source.Country))
                {
                    continue;
                }

                locations[i].Localizations =
                [
                    ..locations[i].Localizations.Where(x => !string.Equals(x.Culture, culture, StringComparison.OrdinalIgnoreCase)),
                    new AzureJobLocationLocalization
                    {
                        Culture = culture,
                        City = !string.IsNullOrWhiteSpace(source.City) ? source.City : null,
                        Region = !string.IsNullOrWhiteSpace(source.Region) ? source.Region : null,
                        Country = !string.IsNullOrWhiteSpace(source.Country) ? source.Country : null
                    }
                ];
            }
        }

        private static WorkdayLocation? FindMatchingLocation(IReadOnlyList<WorkdayLocation> sources, AzureJobLocation location, int index)
        {
            var match = sources.FirstOrDefault(source =>
                string.Equals(source.Name, location.Identifier, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                return match;
            }

            return index < sources.Count ? sources[index] : null;
        }

        /// <summary>
        /// Maps the job locations from the Workday job model to the Azure job model
        /// </summary>
        private static AzureJobLocation[] MapJobLocationsFor(WorkdayJob job)
        {
            if (job.Locations == null || job.Locations.Count == 0)
            {
                return [];
            }

            return job.Locations.Select(l => new AzureJobLocation()
            {
                City = l.City ?? l.Name,
                Country = l.Country,
                CountryCode = l.CountryCode,
                Region = l.Region,
                Identifier = l.Name,
                PostalCode = l.PostalCode,
                Address = l.Address,
                LocationPoint = l.LatLng != null ? GeographyPoint.Create(l.LatLng.Latitude, l.LatLng.Longitude) : null,
            }).ToArray();
        }

        /// <summary>
        /// Maps the salary information from the Workday job model to the Azure job model
        /// </summary>
        private static AzureJobSalary? MapSalaryFor(WorkdayJob job)
        {
            if (job.PayPlan == null)
            {
                return null;
            }

            double? min = job.PayPlan.MinValue;
            double? max = job.PayPlan.MaxValue ?? job.PayPlan.Amount;

            if (min == null && max == null)
            {
                return null;
            }

            return new AzureJobSalary
            {
                MinValue = min,
                MaxValue = max,
                Currency = job.PayPlan.Currency,
                Period = job.PayPlan.Frequency,
                Description = !string.IsNullOrWhiteSpace(job.PayPlan.PayRange) ? job.PayPlan.PayRange : job.PayPlan.Plan
            };
        }

        private KeyValuePair<string, WorkdayJob> GetPrimaryJobEntry(WorkdayJobGroup jobGroup)
        {
            if (jobGroup.Jobs.TryGetValue(workdayConfig.DefaultLanguageCode, out var exactMatch))
            {
                return new KeyValuePair<string, WorkdayJob>(workdayConfig.DefaultLanguageCode, exactMatch);
            }

            var defaultLanguage = GetLanguageRoot(workdayConfig.DefaultLanguageCode);
            var languageMatch = jobGroup.Jobs.FirstOrDefault(x =>
                string.Equals(GetLanguageRoot(x.Key), defaultLanguage, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(languageMatch.Key))
            {
                return languageMatch;
            }

            return jobGroup.Jobs.First();
        }

        private static string? GetLanguageRoot(string? languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                return null;
            }

            var normalizedLanguageCode = languageCode.Trim().Replace('_', '-');
            var separatorIndex = normalizedLanguageCode.IndexOf('-');

            return separatorIndex >= 0
                ? normalizedLanguageCode[..separatorIndex]
                : normalizedLanguageCode;
        }

        /// <summary>
        /// Gets the questionnaire(s) from the Workday job, if available, and converts them to JSON format
        /// </summary>
        /// <summary>
        /// Creates a JSON Dictionary keyed by Language Code containing the questionnaires for that language.
        /// </summary>
        private static string? GetQuestionnaireJsonMap(WorkdayJobGroup jobGroup)
        {
            // Dictionary Key = Language Code (e.g. "en_US"), Value = List of Questionnaires
            var questionMap = new Dictionary<string, List<Questionnaire>>();
            bool hasAnyData = false;

            foreach (var entry in jobGroup.Jobs)
            {
                var languageCode = entry.Key;
                var job = entry.Value;

                // Skip if no questionnaires for this specific language version
                if (job.ExternalQuestionnaireEntry == null && job.ExternalSecondaryQuestionnaireEntry == null)
                {
                    continue;
                }

                var questionnaires = new List<Questionnaire>();

                if (job.ExternalQuestionnaireEntry != null)
                {
                    questionnaires.Add(job.ExternalQuestionnaireEntry.ToQuestionnaire());
                }

                if (job.ExternalSecondaryQuestionnaireEntry != null)
                {
                    questionnaires.Add(job.ExternalSecondaryQuestionnaireEntry.ToQuestionnaire());
                }

                if (questionnaires.Count > 0)
                {
                    questionMap[languageCode] = questionnaires;
                    hasAnyData = true;
                }
            }

            if (!hasAnyData)
            {
                return null;
            }

            // Serialize the Dictionary to JSON
            return JsonSerializer.Serialize(questionMap);
        }
    }
}
