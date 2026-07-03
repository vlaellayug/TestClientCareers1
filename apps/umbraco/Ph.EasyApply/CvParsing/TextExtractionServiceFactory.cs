using Ph.EasyApply.CvParsing.Text;

namespace Ph.EasyApply.CvParsing
{
    /// <summary>
    /// Determines which text extraction service to use based on the file extension.
    /// </summary>
    internal sealed class TextExtractionServiceFactory : ITextExtractionServiceFactory
    {
        private readonly IEnumerable<ITextExtractionService> services;

        public TextExtractionServiceFactory(IEnumerable<ITextExtractionService> services)
        {
            this.services = services;
        }

        public ITextExtractionService GetRequiredService(string filename)
        {
            string extension = Path.GetExtension(filename).ToLowerInvariant();

            return extension switch
            {
                ".pdf" => services.OfType<PdfTextExtractionService>().FirstOrDefault() ?? throw new InvalidOperationException("PDF service not registered."),
                ".docx" => services.OfType<WordTextExtractionService>().FirstOrDefault() ?? throw new InvalidOperationException("Word service not registered."),
                ".rtf" => services.OfType<RichTextExtractionService>().FirstOrDefault() ?? throw new InvalidOperationException("RTF service not registered."),
                _ => throw new ArgumentException($"Unsupported document type. We are unable to parse files of type {extension}")
            };
        }
    }
}
