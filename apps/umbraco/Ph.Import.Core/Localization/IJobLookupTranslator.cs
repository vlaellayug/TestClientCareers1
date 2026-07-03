namespace Ph.Import.Core.Localization
{
    /// <summary>
    /// Provides translated labels for lookup values during import-time lookup generation.
    /// The default registration is a no-op — sites that need translated lookups (e.g. backed
    /// by <c>Ph.Cognition</c>'s Azure Translator) supply their own implementation.
    /// </summary>
    public interface IJobLookupTranslator
    {
        /// <summary>
        /// Returns a culture → label dictionary for the supplied (field, value) pair.
        /// An empty dictionary signals "no translations available".
        /// </summary>
        Task<IReadOnlyDictionary<string, string>> TranslateLabelsAsync(string fieldName, string value, IReadOnlyCollection<string> targetCultures, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// No-op default. Returns an empty translation map for every input.
    /// </summary>
    public sealed class NullJobLookupTranslator : IJobLookupTranslator
    {
        private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>(0);

        public Task<IReadOnlyDictionary<string, string>> TranslateLabelsAsync(string fieldName, string value, IReadOnlyCollection<string> targetCultures, CancellationToken cancellationToken = default)
            => Task.FromResult(Empty);
    }
}
