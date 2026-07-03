using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.ContentBlocks;

namespace Ph.Tests.ContentBlocks
{
    [TestClass]
    public sealed class ContentBlocksGreeterTests
    {
        [TestMethod]
        public void Greet_ReturnsExpectedVersionedMessage()
        {
            string result = ContentBlocksGreeter.Greet();

            Assert.AreEqual("Hello from HappyDance.ContentBlocks v1.0.0", result);
        }
    }
}
