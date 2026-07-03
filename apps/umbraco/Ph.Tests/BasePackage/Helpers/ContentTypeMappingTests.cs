using Ph.BasePackage.Helpers;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class ContentTypeMappingTests
    {
        [TestMethod]
        [DataRow("test.html", "text/html")]
        [DataRow("test.jpg", "image/jpeg")]
        [DataRow("test.JPEG", "image/jpeg")]
        [DataRow("D:\\Websites\\Ph.Creative\\kitten.JPEG", "image/jpeg")]
        [DataRow("test.png", "image/png")]
        [DataRow("c:/somepath/somewhere/Test.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
        [DataRow("test.unknown", "application/octet-stream")]
        public void TestGetContentTypeForFileName(string fileName, string expectedContentType)
        {
            // Act
            var contentType = ContentTypeMapper.GetContentTypeForFileName(fileName);

            // Assert
            Assert.AreEqual(expectedContentType, contentType);
        }

        [TestMethod]
        [DataRow(".html", "text/html")]
        [DataRow(".JPG", "image/jpeg")]
        [DataRow(".png", "image/png")]
        [DataRow(".unknown", "application/octet-stream")]
        public void TestGetContentTypeForExtension(string extension, string expectedContentType)
        {
            // Arrange

            // Act
            var contentType = ContentTypeMapper.GetContentTypeForExtension(extension);

            // Assert
            Assert.AreEqual(expectedContentType, contentType);
        }

        [TestMethod]
        [DataRow(".html", "text/html")]
        [DataRow(".jpg", "image/jpeg")]
        [DataRow("jpg", "image/jpeg")]
        [DataRow(".png", "image/png")]
        [DataRow("PNG", "image/png")]
        [DataRow(".unknown", "application/octet-stream")]
        public void TestGetFileTypeForExtension(string extension, string expectedContentType)
        {
            // Arrange

            // Act
            var fileType = ContentTypeMapper.GetFileTypeForExtension(extension);

            // Assert
            Assert.AreEqual(expectedContentType, fileType.ContentType);
        }
    }
}
