using Ph.Import.Core.Localization;

namespace Ph.JobsBoard.Search
{
    /// <summary>
    /// Resolves a localised label for a <see cref="LocalizedLookupOption"/> against a requested culture,
    /// applying exact → base-language → default fallback.
    /// </summary>
    public interface ILookupLabelResolver
    {
        string Resolve(LocalizedLookupOption option, string? culture);
    }

    /// <summary>
    /// Default resolver. Performs case-insensitive exact match, then base-language match,
    /// then falls back to <see cref="LocalizedLookupOption.Label"/>.
    /// </summary>
    public sealed class LookupLabelResolver : ILookupLabelResolver
    {
        public string Resolve(LocalizedLookupOption option, string? culture)
        {
            ArgumentNullException.ThrowIfNull(option);

            if (string.IsNullOrWhiteSpace(culture))
            {
                return option.Label;
            }

            var normalized = culture.Trim().Replace('_', '-');

            if (option.Labels.TryGetValue(normalized, out var exact) && !string.IsNullOrWhiteSpace(exact))
            {
                return exact;
            }

            var dashIndex = normalized.IndexOf('-');
            if (dashIndex > 0)
            {
                var baseLanguage = normalized[..dashIndex];
                if (option.Labels.TryGetValue(baseLanguage, out var fallback) && !string.IsNullOrWhiteSpace(fallback))
                {
                    return fallback;
                }
            }

            return option.Label;
        }
    }
}
