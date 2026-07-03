using FluentAssertions;
using Moq;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public class EnhancedLinkResolverTests
    {
        private static EnhancedLinkResolver CreateResolver(
            Mock<IPublishedSnapshotAccessor>? accessor = null,
            Mock<IPublishedUrlProvider>? urlProvider = null)
        {
            accessor ??= new Mock<IPublishedSnapshotAccessor>();
            urlProvider ??= new Mock<IPublishedUrlProvider>();
            return new EnhancedLinkResolver(accessor.Object, urlProvider.Object);
        }

        [TestMethod]
        public void Resolve_NullOrWhitespace_ReturnsEmpty()
        {
            var resolver = CreateResolver();

            resolver.Resolve(null, false).Should().BeEmpty();
            resolver.Resolve("   ", false).Should().BeEmpty();
        }

        [TestMethod]
        public void Resolve_MalformedJson_ReturnsEmpty()
        {
            var resolver = CreateResolver();

            resolver.Resolve("not json", false).Should().BeEmpty();
        }

        [TestMethod]
        public void Resolve_ExternalLinks_MapsFields()
        {
            var resolver = CreateResolver();
            var json = "[{\"name\":\"Apply\",\"url\":\"https://x.test/apply\",\"target\":\"_blank\",\"queryString\":\"?a=1\",\"fields\":{\"buttonType\":\"primary\",\"buttonColor\":\"red\"}}]";

            var result = resolver.Resolve(json, false).ToList();

            result.Should().HaveCount(1);
            result[0].Fields.Should().NotBeNull();
            result[0].Fields!["buttonType"].Should().Be("primary");
            result[0].Fields!["buttonColor"].Should().Be("red");
            result[0].Link.Name.Should().Be("Apply");
            result[0].Link.Type.Should().Be(LinkType.External);
            result[0].Link.Url.Should().Be("https://x.test/apply?a=1");
        }

        [TestMethod]
        public void Resolve_NoFields_IsNullOrEmpty()
        {
            var resolver = CreateResolver();
            var json = "[{\"name\":\"Apply\",\"url\":\"https://x.test\"}]";

            var result = resolver.Resolve(json, false).ToList();

            result.Should().HaveCount(1);
            (result[0].Fields is null || result[0].Fields!.Count == 0).Should().BeTrue();
        }

        [TestMethod]
        public void Resolve_ReservedFieldKeys_AreSkipped()
        {
            var resolver = CreateResolver();
            var json = "[{\"name\":\"Apply\",\"url\":\"https://x.test\",\"fields\":{\"buttonType\":\"primary\",\"title\":\"hack\",\"target\":\"x\"}}]";

            var result = resolver.Resolve(json, false).ToList();

            result[0].Fields!.Should().ContainKey("buttonType");
            result[0].Fields!.Should().NotContainKey("title");
            result[0].Fields!.Should().NotContainKey("target");
        }

        [TestMethod]
        public void Resolve_ContentLink_ResolvesNameAndUrlFromSnapshot()
        {
            var guid = Guid.NewGuid();
            var udi = new GuidUdi(Constants.UdiEntityType.Document, guid);

            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(t => t.ItemType).Returns(PublishedItemType.Content);

            var content = new Mock<IPublishedContent>();
            content.SetupGet(c => c.Name).Returns("Careers");
            content.SetupGet(c => c.ContentType).Returns(contentType.Object);

            var contentCache = new Mock<IPublishedContentCache>();
            contentCache.Setup(c => c.GetById(false, guid)).Returns(content.Object);

            var snapshot = new Mock<IPublishedSnapshot>();
            snapshot.SetupGet(s => s.Content).Returns(contentCache.Object);

            var accessor = new Mock<IPublishedSnapshotAccessor>();
            IPublishedSnapshot? outSnapshot = snapshot.Object;
            accessor.Setup(a => a.TryGetPublishedSnapshot(out outSnapshot)).Returns(true);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(u => u.GetUrl(content.Object, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<Uri?>()))
                .Returns("/careers");

            var resolver = CreateResolver(accessor, urlProvider);
            var json = $"[{{\"udi\":\"{udi}\",\"fields\":{{\"buttonType\":\"secondary\"}}}}]";

            var result = resolver.Resolve(json, false).ToList();

            result.Should().HaveCount(1);
            result[0].Fields!["buttonType"].Should().Be("secondary");
            result[0].Link.Name.Should().Be("Careers");
            result[0].Link.Type.Should().Be(LinkType.Content);
            result[0].Link.Url.Should().Be("/careers");
            result[0].Link.Content.Should().BeSameAs(content.Object);
        }

        [TestMethod]
        public void Resolve_ContentLink_PrefersLiveNameAndUrlOverStoredValues()
        {
            var guid = Guid.NewGuid();
            var udi = new GuidUdi(Constants.UdiEntityType.Document, guid);

            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(t => t.ItemType).Returns(PublishedItemType.Content);

            var content = new Mock<IPublishedContent>();
            content.SetupGet(c => c.Name).Returns("New Name");
            content.SetupGet(c => c.ContentType).Returns(contentType.Object);

            var contentCache = new Mock<IPublishedContentCache>();
            contentCache.Setup(c => c.GetById(false, guid)).Returns(content.Object);

            var snapshot = new Mock<IPublishedSnapshot>();
            snapshot.SetupGet(s => s.Content).Returns(contentCache.Object);

            var accessor = new Mock<IPublishedSnapshotAccessor>();
            IPublishedSnapshot? outSnapshot = snapshot.Object;
            accessor.Setup(a => a.TryGetPublishedSnapshot(out outSnapshot)).Returns(true);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(u => u.GetUrl(content.Object, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<Uri?>()))
                .Returns("/new-url");

            var resolver = CreateResolver(accessor, urlProvider);
            // Stored name/url are stale snapshots captured when the link was picked; after the
            // target node is renamed/moved the resolver must reflect the node's current values.
            var json = $"[{{\"name\":\"Old Name\",\"url\":\"/old-url\",\"udi\":\"{udi}\"}}]";

            var result = resolver.Resolve(json, false).ToList();

            result.Should().HaveCount(1);
            result[0].Link.Name.Should().Be("New Name");
            result[0].Link.Url.Should().Be("/new-url");
        }

        [TestMethod]
        public void Resolve_UnresolvableContent_IsSkipped()
        {
            var guid = Guid.NewGuid();
            var udi = new GuidUdi(Constants.UdiEntityType.Document, guid);

            var contentCache = new Mock<IPublishedContentCache>();
            contentCache.Setup(c => c.GetById(false, guid)).Returns((IPublishedContent?)null);

            var snapshot = new Mock<IPublishedSnapshot>();
            snapshot.SetupGet(s => s.Content).Returns(contentCache.Object);

            var accessor = new Mock<IPublishedSnapshotAccessor>();
            IPublishedSnapshot? outSnapshot = snapshot.Object;
            accessor.Setup(a => a.TryGetPublishedSnapshot(out outSnapshot)).Returns(true);

            var resolver = CreateResolver(accessor);
            var json = $"[{{\"udi\":\"{udi}\",\"fields\":{{\"buttonType\":\"primary\"}}}}]";

            resolver.Resolve(json, false).Should().BeEmpty();
        }

        [TestMethod]
        public void Resolve_ElementTypeContent_IsSkipped()
        {
            var guid = Guid.NewGuid();
            var udi = new GuidUdi(Constants.UdiEntityType.Document, guid);

            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(t => t.ItemType).Returns(PublishedItemType.Element);

            var content = new Mock<IPublishedContent>();
            content.SetupGet(c => c.ContentType).Returns(contentType.Object);

            var contentCache = new Mock<IPublishedContentCache>();
            contentCache.Setup(c => c.GetById(false, guid)).Returns(content.Object);

            var snapshot = new Mock<IPublishedSnapshot>();
            snapshot.SetupGet(s => s.Content).Returns(contentCache.Object);

            var accessor = new Mock<IPublishedSnapshotAccessor>();
            IPublishedSnapshot? outSnapshot = snapshot.Object;
            accessor.Setup(a => a.TryGetPublishedSnapshot(out outSnapshot)).Returns(true);

            var resolver = CreateResolver(accessor);
            var json = $"[{{\"udi\":\"{udi}\",\"fields\":{{\"buttonType\":\"primary\"}}}}]";

            resolver.Resolve(json, false).Should().BeEmpty();
        }

        [TestMethod]
        public void Resolve_MediaLink_ResolvesViaMediaCache()
        {
            var guid = Guid.NewGuid();
            var udi = new GuidUdi(Constants.UdiEntityType.Media, guid);

            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(t => t.ItemType).Returns(PublishedItemType.Media);

            var media = new Mock<IPublishedContent>();
            media.SetupGet(m => m.Name).Returns("Hero Image");
            media.SetupGet(m => m.ContentType).Returns(contentType.Object);

            var mediaCache = new Mock<IPublishedMediaCache>();
            mediaCache.Setup(c => c.GetById(false, guid)).Returns(media.Object);

            var snapshot = new Mock<IPublishedSnapshot>();
            snapshot.SetupGet(s => s.Media).Returns(mediaCache.Object);

            var accessor = new Mock<IPublishedSnapshotAccessor>();
            IPublishedSnapshot? outSnapshot = snapshot.Object;
            accessor.Setup(a => a.TryGetPublishedSnapshot(out outSnapshot)).Returns(true);

            var resolver = CreateResolver(accessor);
            var json = $"[{{\"udi\":\"{udi}\",\"fields\":{{\"buttonType\":\"icon\"}}}}]";

            var result = resolver.Resolve(json, false).ToList();

            result.Should().HaveCount(1);
            result[0].Fields!["buttonType"].Should().Be("icon");
            result[0].Link.Type.Should().Be(LinkType.Media);
            result[0].Link.Name.Should().Be("Hero Image");
            // The Url extension reads the 'umbracoFile' property for media items; the mock has no
            // such property, so Url resolves to null — verified here to confirm null-null hardening.
            result[0].Link.Url.Should().BeNull();
        }

        [TestMethod]
        public void Resolve_PreviewTrue_ThreadsPreviewToGetById()
        {
            var guid = Guid.NewGuid();
            var udi = new GuidUdi(Constants.UdiEntityType.Document, guid);

            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(t => t.ItemType).Returns(PublishedItemType.Content);

            var content = new Mock<IPublishedContent>();
            content.SetupGet(c => c.Name).Returns("Draft Page");
            content.SetupGet(c => c.ContentType).Returns(contentType.Object);

            var contentCache = new Mock<IPublishedContentCache>();
            // Only returns the item when preview=true
            contentCache.Setup(c => c.GetById(true, guid)).Returns(content.Object);
            contentCache.Setup(c => c.GetById(false, guid)).Returns((IPublishedContent?)null);

            var snapshot = new Mock<IPublishedSnapshot>();
            snapshot.SetupGet(s => s.Content).Returns(contentCache.Object);

            var accessor = new Mock<IPublishedSnapshotAccessor>();
            IPublishedSnapshot? outSnapshot = snapshot.Object;
            accessor.Setup(a => a.TryGetPublishedSnapshot(out outSnapshot)).Returns(true);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(u => u.GetUrl(content.Object, It.IsAny<UrlMode>(), It.IsAny<string?>(), It.IsAny<Uri?>()))
                .Returns("/draft-page");

            var resolver = CreateResolver(accessor, urlProvider);
            var json = $"[{{\"udi\":\"{udi}\",\"fields\":{{\"buttonType\":\"primary\"}}}}]";

            var result = resolver.Resolve(json, preview: true).ToList();

            result.Should().HaveCount(1);
            result[0].Link.Name.Should().Be("Draft Page");
            result[0].Link.Url.Should().Be("/draft-page");
        }
    }
}
