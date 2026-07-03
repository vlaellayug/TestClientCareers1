using System.Text;
using Ph.BasePackage.Helpers;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Ph.EasyApply.CvParsing.Text
{
    /// <summary>
    /// PDF text extraction using Pdf Pig.
    /// </summary>
    internal sealed class PdfTextExtractionService : ITextExtractionService
    {
        private static readonly ParsingOptions? options = new()
        {
            SkipMissingFonts = true,
            UseLenientParsing = true,
        };

        public TextResponse ExtractText(Stream fileStream, bool compact = false)
        {
            var response = new TextResponse();
            StringBuilder textBuffer = new(512);

            using (PdfDocument document = PdfDocument.Open(fileStream, options))
            {
                foreach (Page page in document.GetPages())
                {
                    textBuffer.Append(page.Text);
                }
            }

            if (compact)
            {
                StringHelper.CompactWhitespace(textBuffer);
            }

            response.Text = textBuffer.ToString();
            return response;
        }
    }
}
