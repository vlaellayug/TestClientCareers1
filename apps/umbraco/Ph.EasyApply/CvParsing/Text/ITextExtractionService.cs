namespace Ph.EasyApply.CvParsing.Text
{
    /// <summary>
    /// Extracts text from an uploaded CV file stream.
    /// </summary>
    internal interface ITextExtractionService
    {
        TextResponse ExtractText(Stream fileStream, bool compact = false);
    }
}
