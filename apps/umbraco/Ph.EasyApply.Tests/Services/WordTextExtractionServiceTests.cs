using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Ph.EasyApply.CvParsing;
using Ph.EasyApply.CvParsing.Text;

namespace Ph.EasyApply.Tests.Services
{
    [TestClass]
    public sealed class WordTextExtractionServiceTests
    {
        [TestMethod]
        public void ExtractText_EncryptedOrRightsManagedDocx_ThrowsValidationException()
        {
            // OLE Compound File header used by encrypted / IRM-protected Office documents.
            var oleContainer = new MemoryStream([0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0x00, 0x00]);
            var service = new WordTextExtractionService();

            var ex = Assert.ThrowsExactly<CvParsingValidationException>(() => service.ExtractText(oleContainer));

            StringAssert.Contains(ex.Message, "Information Rights Management");
        }

        [TestMethod]
        public void ExtractText_ValidDocx_ReturnsText()
        {
            using var stream = new MemoryStream();
            CreateWordDocument(stream, "Hello CV parser");
            stream.Position = 0;

            var service = new WordTextExtractionService();
            var result = service.ExtractText(stream);

            StringAssert.Contains(result.Text, "Hello CV parser");
        }

        private static void CreateWordDocument(Stream stream, string text)
        {
            using var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, autoSave: true);
            var mainPart = doc.AddMainDocumentPart();
            mainPart.Document = new Document(new Body(new Paragraph(new Run(new Text(text)))));
            mainPart.Document.Save();
        }
    }
}
