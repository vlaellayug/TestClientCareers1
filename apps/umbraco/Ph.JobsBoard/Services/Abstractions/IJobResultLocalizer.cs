using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Substitutes culture-specific values onto <see cref="AzureJobResult"/> instances after a search.
    /// Driven by <see cref="Ph.Azure.Search.MultilingualSearchOptions"/> — when the options are disabled
    /// or no culture is supplied, calls are a no-op.
    /// </summary>
    public interface IJobResultLocalizer
    {
        /// <summary>
        /// Writes localised values onto the supplied result for each field declared in
        /// <see cref="Ph.Azure.Search.MultilingualSearchOptions.LocalizedDisplayFields"/>.
        /// </summary>
        void Apply(AzureJobResult result, string? culture);

        /// <summary>
        /// Applies localisation to every result in the supplied sequence.
        /// </summary>
        void ApplyAll(IEnumerable<AzureJobResult> results, string? culture);
    }
}
