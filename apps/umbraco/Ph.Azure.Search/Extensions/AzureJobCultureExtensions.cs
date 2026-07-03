using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Search.Extensions
{
    /// <summary>
    /// Culture-specific property access extensions for Azure jobs.
    /// Resolution order for <see cref="GetCulturePropertyValue{T}"/>:
    /// <list type="number">
    ///   <item>An entry in <see cref="AzureJobResult.LocalizedFields"/> matching field + culture (exact, then base language).</item>
    ///   <item>A suffixed property on the runtime type (e.g. <c>Title_De</c>) — supports per-site overrides via derived models.</item>
    ///   <item>The base property value.</item>
    /// </list>
    /// Suffixed-property lookups use compiled delegates cached by (type, field, culture) to avoid repeated reflection.
    /// </summary>
    public static class AzureJobCultureExtensions
    {
        private static readonly ConcurrentDictionary<(Type Type, string Field, string Culture), Func<object, string?>> PropertyGetterCache = new();

        /// <summary>
        /// Gets the value of a culture-specific property from the supplied job result.
        /// </summary>
        /// <typeparam name="T">A type derived from <see cref="AzureJobResult"/>.</typeparam>
        /// <param name="job">The job result instance to read from.</param>
        /// <param name="field">Base property name (e.g. <c>Title</c>).</param>
        /// <param name="culture">Requested culture (e.g. <c>es</c>, <c>en-GB</c>). When null/empty the base value is returned.</param>
        public static string? GetCulturePropertyValue<T>(this T job, string field, string? culture) where T : AzureJobResult
        {
            ArgumentNullException.ThrowIfNull(job);
            ArgumentException.ThrowIfNullOrWhiteSpace(field);

            var normalizedCulture = NormalizeCultureKey(culture);

            if (!string.IsNullOrEmpty(normalizedCulture))
            {
                // 1. Try the LocalizedFields collection.
                var fromCollection = TryGetFromLocalizedFields(job, field, culture, normalizedCulture);
                if (fromCollection != null)
                {
                    return fromCollection;
                }

                // 2. Try a suffixed property (e.g. Title_De). Cached.
                var localizedKey = (job.GetType(), field, normalizedCulture);
                var localizedGetter = PropertyGetterCache.GetOrAdd(
                    localizedKey,
                    static k => CreateGetter(k.Type, k.Field, k.Culture));

                var localizedValue = localizedGetter(job);
                if (!string.IsNullOrWhiteSpace(localizedValue))
                {
                    return localizedValue;
                }
            }

            // 3. Fall back to the base property.
            var baseKey = (job.GetType(), field, string.Empty);
            var baseGetter = PropertyGetterCache.GetOrAdd(
                baseKey,
                static k => CreateGetter(k.Type, k.Field, k.Culture));

            return baseGetter(job);
        }

        /// <summary>
        /// Builds the suffixed search field name (e.g. <c>Title_De</c>) for the supplied base field and culture.
        /// Returns the bare field name when no culture is supplied.
        /// </summary>
        public static string GetCultureSearchField(string field, string? culture)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(field);

            var normalizedCulture = NormalizeCultureKey(culture);
            if (normalizedCulture.Length == 0)
            {
                return field;
            }

            var formattedCulture = FormatCultureSuffix(normalizedCulture);
            return string.Create(
                field.Length + 1 + formattedCulture.Length,
                (field, formattedCulture),
                static (span, state) =>
                {
                    state.field.AsSpan().CopyTo(span);
                    span[state.field.Length] = '_';
                    state.formattedCulture.AsSpan().CopyTo(span[(state.field.Length + 1)..]);
                });
        }

        /// <summary>
        /// Returns true when the supplied culture is supported by the options
        /// (or when no <see cref="MultilingualSearchOptions.SupportedCultures"/> are configured).
        /// </summary>
        public static bool IsCultureSupported(string? culture, MultilingualSearchOptions? options)
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                return false;
            }

            if (options is null || options.SupportedCultures.Length == 0)
            {
                return true;
            }

            var trimmed = culture.Trim();
            var baseLanguage = trimmed.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];

            foreach (var supported in options.SupportedCultures)
            {
                if (string.IsNullOrWhiteSpace(supported))
                {
                    continue;
                }

                if (string.Equals(supported, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var supportedBase = supported.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];
                if (string.Equals(supportedBase, baseLanguage, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? TryGetFromLocalizedFields(AzureJobResult source, string field, string? rawCulture, string normalizedCulture)
        {
            if (source.LocalizedFields == null || source.LocalizedFields.Length == 0)
            {
                return null;
            }

            // Prefer an exact match on the supplied culture (e.g. "es-ES") for region-specific overrides.
            if (!string.IsNullOrWhiteSpace(rawCulture))
            {
                var trimmed = rawCulture.Trim();
                foreach (var entry in source.LocalizedFields)
                {
                    if (string.Equals(entry.Field, field, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(entry.Culture, trimmed, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(entry.Value))
                    {
                        return entry.Value;
                    }
                }
            }

            // Fall back to a base-language match (e.g. requested "es-ES" matches stored "es").
            foreach (var entry in source.LocalizedFields)
            {
                if (!string.Equals(entry.Field, field, StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace(entry.Value))
                {
                    continue;
                }

                var entryBase = string.IsNullOrWhiteSpace(entry.Culture)
                    ? string.Empty
                    : entry.Culture.Split('-', StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();

                if (string.Equals(entryBase, normalizedCulture, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Value;
                }
            }

            return null;
        }

        private static Func<object, string?> CreateGetter(Type type, string field, string culture)
        {
            var propertyName = culture.Length == 0
                ? field
                : GetCultureSearchField(field, culture);

            var property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

            if (property is null)
            {
                return static _ => null;
            }

            var objParam = Expression.Parameter(typeof(object), "obj");
            var typedObj = Expression.Convert(objParam, type);
            var propertyAccess = Expression.Property(typedObj, property);

            if (property.PropertyType == typeof(string))
            {
                var cast = Expression.Convert(propertyAccess, typeof(string));
                return Expression.Lambda<Func<object, string?>>(cast, objParam).Compile();
            }

            var boxed = Expression.Convert(propertyAccess, typeof(object));
            var toStringMethod = typeof(object).GetMethod(nameof(ToString))!;

            var body = Expression.Condition(
                Expression.Equal(boxed, Expression.Constant(null)),
                Expression.Constant(null, typeof(string)),
                Expression.Call(boxed, toStringMethod));

            return Expression.Lambda<Func<object, string?>>(body, objParam).Compile();
        }

        private static string NormalizeCultureKey(string? culture)
        {
            if (string.IsNullOrWhiteSpace(culture))
            {
                return string.Empty;
            }

            return culture.Trim()
                .Split('-', StringSplitOptions.RemoveEmptyEntries)[0]
                .ToLowerInvariant();
        }

        private static string FormatCultureSuffix(string culture)
        {
            return culture.FirstLetterToUpperCase().Replace('-', '_');
        }
    }
}
