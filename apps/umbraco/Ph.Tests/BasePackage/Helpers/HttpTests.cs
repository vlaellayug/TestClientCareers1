using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class HttpTests
    {
        /// <summary>
        /// Tests that HasSameOriginHeader returns true when the HttpRequest has "Sec-Fetch-Site" set to "same-origin".
        /// </summary>
        [TestMethod]
        public void HasSameOriginHeader_HttpRequest_SameOrigin_ReturnsTrue()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Headers["Sec-Fetch-Site"] = "same-origin";

            // Act
            bool result = context.Request.HasSameOriginHeader();

            // Assert
            Assert.IsTrue(result, "Expected HasSameOriginHeader to return true when Sec-Fetch-Site is 'same-origin'.");
        }

        /// <summary>
        /// Tests that HasSameOriginHeader returns false when the HttpRequest has "Sec-Fetch-Site" set to a value other than "same-origin".
        /// </summary>
        [TestMethod]
        public void HasSameOriginHeader_HttpRequest_NotSameOrigin_ReturnsFalse()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Headers["Sec-Fetch-Site"] = "cross-site";

            // Act
            bool result = context.Request.HasSameOriginHeader();

            // Assert
            Assert.IsFalse(result, "Expected HasSameOriginHeader to return false when Sec-Fetch-Site is not 'same-origin'.");
        }

        /// <summary>
        /// Tests that HasSameOriginHeader returns false when the HttpRequest does not have the "Sec-Fetch-Site" header.
        /// </summary>
        [TestMethod]
        public void HasSameOriginHeader_HttpRequest_NoHeader_ReturnsFalse()
        {
            // Arrange
            var context = new DefaultHttpContext();

            // Act
            bool result = context.Request.HasSameOriginHeader();

            // Assert
            Assert.IsFalse(result, "Expected HasSameOriginHeader to return false when Sec-Fetch-Site header is missing.");
        }

        /// <summary>
        /// Tests that HasSameOriginHeader returns true when the IHeaderDictionary has "Sec-Fetch-Site" set to "same-origin".
        /// </summary>
        [TestMethod]
        public void HasSameOriginHeader_HeaderDictionary_SameOrigin_ReturnsTrue()
        {
            // Arrange
            IHeaderDictionary headers = new HeaderDictionary
            {
                { "Sec-Fetch-Site", "same-origin" }
            };

            // Act
            bool result = headers.HasSameOriginHeader();

            // Assert
            Assert.IsTrue(result, "Expected HasSameOriginHeader to return true when Sec-Fetch-Site is 'same-origin'.");
        }

        /// <summary>
        /// Tests that HasSameOriginHeader returns false when the IHeaderDictionary has "Sec-Fetch-Site" set to a value other than "same-origin".
        /// </summary>
        [TestMethod]
        public void HasSameOriginHeader_HeaderDictionary_NotSameOrigin_ReturnsFalse()
        {
            // Arrange
            IHeaderDictionary headers = new HeaderDictionary
            {
                { "Sec-Fetch-Site", "cross-site" }
            };

            // Act
            bool result = headers.HasSameOriginHeader();

            // Assert
            Assert.IsFalse(result, "Expected HasSameOriginHeader to return false when Sec-Fetch-Site is not 'same-origin'.");
        }

        /// <summary>
        /// Tests that HasSameOriginHeader returns false when the IHeaderDictionary does not contain the "Sec-Fetch-Site" header.
        /// </summary>
        [TestMethod]
        public void HasSameOriginHeader_HeaderDictionary_NoHeader_ReturnsFalse()
        {
            // Arrange
            IHeaderDictionary headers = new HeaderDictionary();

            // Act
            bool result = headers.HasSameOriginHeader();

            // Assert
            Assert.IsFalse(result, "Expected HasSameOriginHeader to return false when Sec-Fetch-Site header is missing.");
        }
    }
}
