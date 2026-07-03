using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;

namespace Ph.Tests.BasePackage.Extensions
{
    [TestClass()]
    public class LinkExtensionTests
    {
        [TestMethod]
        public void Link_IsValid()
        {
            Link link = new()
            {
                Url = "https://www.google.com",
                Name = "Google",
                Type = LinkType.External,
                Target = "_blank",
                Udi = new GuidUdi("document", Guid.NewGuid())
            };

            Assert.IsTrue(link.IsValid());

            link = new Link
            {
                Url = "/{localLink:umb://document/ea08de7b2975462bb02d8963d3508bff}",
                Name = "Google",
                Type = LinkType.Content,
                Udi = new GuidUdi("document", Guid.NewGuid())
            };

            Assert.IsTrue(link.IsValid());
        }

        [TestMethod]
        public void Link_IsInValid()
        {
            Link link = new()
            {
                Url = "#",
                Name = "Empty",
                Type = LinkType.Content,
                Udi = new GuidUdi("document", Guid.NewGuid())
            };

            Assert.IsFalse(link.IsValid());

            link = new Link
            {
                Url = "",
                Name = "Empty",
                Type = LinkType.Content,
                Udi = new GuidUdi("document", Guid.NewGuid())
            };

            Assert.IsFalse(link.IsValid());
        }
    }
}
