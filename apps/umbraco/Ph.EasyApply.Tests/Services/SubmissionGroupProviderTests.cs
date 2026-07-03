using Microsoft.AspNetCore.Http;
using Ph.EasyApply.Api.Services;

namespace Ph.EasyApply.Tests.Services
{
    [TestClass]
    public sealed class SubmissionGroupProviderTests
    {
        [TestMethod]
        public void GetOrCreate_ReturnsExistingCookieValue()
        {
            var provider = new SubmissionGroupProvider();
            var context = new DefaultHttpContext();
            context.Request.Headers.Cookie = "__Secure-hd_generic_apply=existing-group";

            var result = provider.GetOrCreate(context);

            Assert.AreEqual("existing-group", result);
        }

        [TestMethod]
        public void GetOrCreate_CreatesNewIdentifierWhenCookieMissing()
        {
            var provider = new SubmissionGroupProvider();
            var context = new DefaultHttpContext();

            var result = provider.GetOrCreate(context);

            Assert.AreEqual(32, result.Length);
        }
    }
}
