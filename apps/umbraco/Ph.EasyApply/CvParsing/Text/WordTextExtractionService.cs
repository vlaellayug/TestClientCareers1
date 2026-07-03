using DocumentFormat.OpenXml.Packaging;
using Ph.BasePackage.Helpers;

namespace Ph.EasyApply.CvParsing.Text
{
    /// <summary>
    /// Text extraction service using Open XML.
    /// </summary>
    internal sealed class WordTextExtractionService : ITextExtractionService
    {
        // OLE Compound File Binary header. A real .docx is an OPC (zip) package, so these bytes
        // indicate an encrypted / Rights-Management-protected Word document masquerading as .docx.
        private static readonly byte[] OleCompoundFileSignature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

        public TextResponse ExtractText(Stream fileStream, bool compact = false)
        {
            string? extractedText;

            if (IsEncryptedOfficeContainer(fileStream))
            {
                throw new CvParsingValidationException(
                    "This Word document is password protected or restricted by Information Rights Management and cannot be read. " +
                    "Please remove the protection or save an unprotected copy, then upload it again.");
            }

            using (WordprocessingDocument doc = WordprocessingDocument.Open(fileStream, false))
            {
                extractedText = doc.MainDocumentPart?.Document?.InnerText;
            }

            if (string.IsNullOrEmpty(extractedText))
            {
                return new TextResponse();
            }

            if (compact)
            {
                extractedText = StringHelper.CompactWhitespace(extractedText);
            }

            return new TextResponse
            {
                Text = extractedText
            };
        }

        /// <summary>
        /// Detects whether the stream is an OLE Compound File container rather than an Open XML
        /// package. Encrypted and Rights-Management-protected Office files are wrapped in this
        /// format, so the leading signature distinguishes a protected document from a genuinely
        /// malformed or non-Word file.
        /// </summary>
        private static bool IsEncryptedOfficeContainer(Stream fileStream)
        {
            if (!fileStream.CanSeek)
            {
                return false;
            }

            var origin = fileStream.Position;

            try
            {
                Span<byte> header = stackalloc byte[OleCompoundFileSignature.Length];
                var read = fileStream.Read(header);

                return read == OleCompoundFileSignature.Length
                    && header.SequenceEqual(OleCompoundFileSignature);
            }
            finally
            {
                fileStream.Position = origin;
            }
        }
    }
}
