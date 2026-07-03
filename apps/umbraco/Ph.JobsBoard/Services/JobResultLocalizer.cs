using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Default <see cref="IJobResultLocalizer"/>. Reads from <see cref="AzureJobResult.LocalizedFields"/>
    /// (and falls back to suffixed properties via <see cref="AzureJobCultureExtensions"/>) and writes the
    /// resolved value onto the matching property of the result.
    /// </summary>
    public sealed class JobResultLocalizer : IJobResultLocalizer
    {
        private static readonly string[] LegacyFallbackFields = ["Title", "Description"];

        private static readonly ConcurrentDictionary<(Type Type, string Field), Action<object, string>?> SetterCache = new();

        private readonly IOptions<MultilingualSearchOptions> options;
        private readonly IOptions<AzureSearchConfig> searchConfig;

        public JobResultLocalizer(IOptions<MultilingualSearchOptions> options, IOptions<AzureSearchConfig> searchConfig)
        {
            this.options = options;
            this.searchConfig = searchConfig;
        }

        public void Apply(AzureJobResult result, string? culture)
        {
            ArgumentNullException.ThrowIfNull(result);

            var hasFields = TryResolveActiveFields(culture, out var fields);
            var settings = options.Value;
            var hasComplexLocalisation = settings.Enabled
                && !string.IsNullOrEmpty(culture)
                && culture != settings.DefaultCulture
                && AzureJobCultureExtensions.IsCultureSupported(culture, settings)
                && (settings.LocalizeTeamDisplay || settings.LocalizeLocationDisplay);

            if (!hasFields && !hasComplexLocalisation)
            {
                return;
            }

            if (hasFields)
            {
                ApplyFields(result, culture, fields);
            }

            if (hasComplexLocalisation)
            {
                ApplyComplexLocalisations(result, culture!, settings);
            }
        }

        public void ApplyAll(IEnumerable<AzureJobResult> results, string? culture)
        {
            ArgumentNullException.ThrowIfNull(results);

            var hasFields = TryResolveActiveFields(culture, out var fields);
            var settings = options.Value;
            var hasComplexLocalisation = settings.Enabled
                && !string.IsNullOrEmpty(culture)
                && culture != settings.DefaultCulture
                && AzureJobCultureExtensions.IsCultureSupported(culture, settings)
                && (settings.LocalizeTeamDisplay || settings.LocalizeLocationDisplay);

            if (!hasFields && !hasComplexLocalisation)
            {
                return;
            }

            foreach (var result in results)
            {
                if (hasFields)
                {
                    ApplyFields(result, culture, fields);
                }

                if (hasComplexLocalisation)
                {
                    ApplyComplexLocalisations(result, culture!, settings);
                }
            }
        }

        private static void ApplyComplexLocalisations(AzureJobResult result, string culture, MultilingualSearchOptions settings)
        {
            if (settings.LocalizeTeamDisplay && result.Teams is { Length: > 0 })
            {
                foreach (var team in result.Teams)
                {
                    var match = FindLocalisation(team.Localizations, culture);
                    if (match is null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(match.Name))
                    {
                        team.Name = match.Name;
                    }

                    if (!string.IsNullOrEmpty(match.SubTeam))
                    {
                        team.SubTeam = match.SubTeam;
                    }
                }
            }

            if (settings.LocalizeLocationDisplay && result.Locations is { Length: > 0 })
            {
                foreach (var location in result.Locations)
                {
                    var match = FindLocalisation(location.Localizations, culture);
                    if (match is null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(match.City))
                    {
                        location.City = match.City;
                    }

                    if (!string.IsNullOrEmpty(match.Region))
                    {
                        location.Region = match.Region;
                    }

                    if (!string.IsNullOrEmpty(match.Country))
                    {
                        location.Country = match.Country;
                    }
                }
            }
        }

        private static AzureJobTeamLocalization? FindLocalisation(AzureJobTeamLocalization[]? entries, string culture)
        {
            if (entries is null || entries.Length == 0)
            {
                return null;
            }

            var trimmed = culture.Trim();
            var baseLanguage = trimmed.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];

            AzureJobTeamLocalization? baseMatch = null;
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Culture))
                {
                    continue;
                }

                if (string.Equals(entry.Culture, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }

                var entryBase = entry.Culture.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];
                if (baseMatch is null && string.Equals(entryBase, baseLanguage, StringComparison.OrdinalIgnoreCase))
                {
                    baseMatch = entry;
                }
            }

            return baseMatch;
        }

        private static AzureJobLocationLocalization? FindLocalisation(AzureJobLocationLocalization[]? entries, string culture)
        {
            if (entries is null || entries.Length == 0)
            {
                return null;
            }

            var trimmed = culture.Trim();
            var baseLanguage = trimmed.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];

            AzureJobLocationLocalization? baseMatch = null;
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Culture))
                {
                    continue;
                }

                if (string.Equals(entry.Culture, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }

                var entryBase = entry.Culture.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];
                if (baseMatch is null && string.Equals(entryBase, baseLanguage, StringComparison.OrdinalIgnoreCase))
                {
                    baseMatch = entry;
                }
            }

            return baseMatch;
        }

        private bool TryResolveActiveFields(string? culture, out IReadOnlyList<string> fields)
        {
            fields = [];

            var settings = options.Value;
            var legacyEnabled = searchConfig.Value.UseCultureSpecificFields;

            if (!settings.Enabled && !legacyEnabled)
            {
                return false;
            }

            if (string.IsNullOrEmpty(culture) || culture == settings.DefaultCulture)
            {
                return false;
            }

            // When MultilingualSearchOptions is enabled, the supported-cultures list gates the call;
            // the legacy path accepts any non-default culture (matches pre-existing behaviour).
            if (settings.Enabled && !AzureJobCultureExtensions.IsCultureSupported(culture, settings))
            {
                return false;
            }

            fields = settings.Enabled && settings.LocalizedDisplayFields.Length > 0
                ? settings.LocalizedDisplayFields
                : LegacyFallbackFields;

            return true;
        }

        private static void ApplyFields(AzureJobResult result, string? culture, IReadOnlyList<string> fields)
        {
            for (var i = 0; i < fields.Count; i++)
            {
                var field = fields[i];
                if (string.IsNullOrWhiteSpace(field))
                {
                    continue;
                }

                var localizedValue = result.GetCulturePropertyValue(field, culture);
                if (string.IsNullOrEmpty(localizedValue))
                {
                    continue;
                }

                var setter = SetterCache.GetOrAdd(
                    (result.GetType(), field),
                    static k => CreateSetter(k.Type, k.Field));

                setter?.Invoke(result, localizedValue);
            }
        }

        private static Action<object, string>? CreateSetter(Type type, string field)
        {
            var property = type.GetProperty(field, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property is null || !property.CanWrite || property.PropertyType != typeof(string))
            {
                return null;
            }

            var instanceParam = Expression.Parameter(typeof(object), "instance");
            var valueParam = Expression.Parameter(typeof(string), "value");
            var typedInstance = Expression.Convert(instanceParam, type);
            var assign = Expression.Assign(Expression.Property(typedInstance, property), valueParam);

            return Expression.Lambda<Action<object, string>>(assign, instanceParam, valueParam).Compile();
        }
    }
}
