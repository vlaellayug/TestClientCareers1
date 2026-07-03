using Ph.JobsBoard.Api.Models;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Models;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Services;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Default <see cref="IAdditionalDetailsBuilder"/>. Resolves each row label from the Umbraco
    /// dictionary for the request culture, falling back to the English label (which is also the
    /// dictionary key) when no dictionary item or translation exists.
    /// </summary>
    public sealed class AdditionalDetailsBuilder : IAdditionalDetailsBuilder
    {
        private readonly ILocalizationService localizationService;

        public AdditionalDetailsBuilder(ILocalizationService localizationService)
        {
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
        }

        public IReadOnlyList<AdditionalDetailItem> Build(JobDetail job, string? culture)
        {
            ArgumentNullException.ThrowIfNull(job);

            // One Add per row, in display order. The label doubles as the dictionary key (matching the
            // codebase convention, e.g. GetDictionaryValue("Apply Now")), so adding a row is a single line.
            var items = new List<AdditionalDetailItem>();

            if (job.HasTeams && !string.IsNullOrEmpty(job.PrimaryTeam.Name))
            {
                items.Add(CreateItem("Category", FieldDisplayFormat.String, job.PrimaryTeam.Name, culture));
            }

            if (job.Salary != null && job.Salary.HasAnyValue())
            {
                items.Add(CreateItem("Salary", FieldDisplayFormat.Salary, job.Salary, culture));
            }

            return items;
        }

        /// <summary>
        /// Builds a single row. <paramref name="label"/> is both the dictionary key and the English fallback.
        /// </summary>
        private AdditionalDetailItem CreateItem(string label, FieldDisplayFormat fieldType, object? value, string? culture)
        {
            return new AdditionalDetailItem
            {
                FieldName = ResolveLabel(label, culture),
                FieldType = fieldType,
                Value = value
            };
        }

        /// <summary>
        /// Returns the dictionary translation for <paramref name="label"/> (used as the dictionary key)
        /// matching <paramref name="culture"/>, or <paramref name="label"/> itself when the culture is
        /// empty, the item is missing, or it has no translation for that culture.
        /// </summary>
        private string ResolveLabel(string label, string? culture)
        {
            if (string.IsNullOrEmpty(culture))
            {
                return label;
            }

            var dictionaryItem = localizationService.GetDictionaryItemByKey(label);
            var translation = dictionaryItem?.Translations
                .FirstOrDefault(t => string.Equals(t.LanguageIsoCode, culture, StringComparison.OrdinalIgnoreCase))?
                .Value;

            return string.IsNullOrEmpty(translation) ? label : translation;
        }
    }
}
