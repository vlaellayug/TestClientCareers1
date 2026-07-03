using Ph.Cognition.Translation.Models;
using Umbraco.Cms.Core.Models;

namespace Ph.Cognition.Translation.Services
{
    public interface IDictionaryTranslationService
    {
        IEnumerable<IDictionaryItem> GetAllDictionaryItems();
        IEnumerable<ILanguage> GetAllLanguages();
        Task<DictionaryTranslationResponse> TranslateDictionary(string? fromCulture = null, bool overwrite = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// Parses and validates a dictionary import CSV without writing anything to the database.
        /// </summary>
        /// <param name="csvStream">The CSV content stream.</param>
        /// <param name="overwrite">Whether existing items would be overwritten (affects skip vs add classification).</param>
        Task<DictionaryImportPreviewResponse> PreviewImportAsync(Stream csvStream, bool overwrite = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// Imports dictionary items from a CSV stream, creating parents as needed and continuing on per-row errors.
        /// </summary>
        /// <param name="csvStream">The CSV content stream.</param>
        /// <param name="overwrite">Whether to overwrite the translations of existing items.</param>
        Task<DictionaryImportResult> RunImportAsync(Stream csvStream, bool overwrite = false, CancellationToken cancellationToken = default);
    }
}