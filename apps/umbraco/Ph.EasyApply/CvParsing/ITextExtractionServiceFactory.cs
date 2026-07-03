using Ph.EasyApply.CvParsing.Text;

namespace Ph.EasyApply.CvParsing
{
    /// <summary>
    /// Resolves a text extraction service for a CV file type.
    /// </summary>
    internal interface ITextExtractionServiceFactory
    {
        ITextExtractionService GetRequiredService(string filename);
    }
}
