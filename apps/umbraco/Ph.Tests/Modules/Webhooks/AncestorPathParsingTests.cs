using Microsoft.Extensions.Options;
using Moq;
using Ph.Modules.Webhooks.Content;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Core.Webhooks;

namespace Ph.Tests.Modules.Webhooks
{
    /// <summary>
    /// Verifies <see cref="CustomContentWebhookEventBase{TNotification,TEntity}.ParseAncestorIdsDeepestFirst"/>,
    /// the path-string parser that backs both the default <c>GetAncestorIdsDeepestFirst</c> and the
    /// move event's pre-move ancestor chain. Exercised through a thin test subclass since the
    /// helper is <c>protected static</c>.
    /// </summary>
    [TestClass]
    public sealed class AncestorPathParsingTests
    {
        [TestMethod]
        public void Parse_ReversesPathAndExcludesSelf()
        {
            var ids = TestHarness.ParsePath("-1,1000,2000,3000", selfId: 3000);

            CollectionAssert.AreEqual(new[] { 2000, 1000 }, ids.ToList());
        }

        [TestMethod]
        public void Parse_ExcludesNonPositiveIds()
        {
            // "-1" (root sentinel) and any malformed entry should be dropped.
            var ids = TestHarness.ParsePath("-1,500,abc,700", selfId: 700);

            CollectionAssert.AreEqual(new[] { 500 }, ids.ToList());
        }

        [TestMethod]
        public void Parse_ReturnsEmptyForNullOrEmptyPath()
        {
            Assert.AreEqual(0, TestHarness.ParsePath(null!, selfId: 1).Count());
            Assert.AreEqual(0, TestHarness.ParsePath(string.Empty, selfId: 1).Count());
        }

        [TestMethod]
        public void Parse_AllowsArbitrarySelfIdSoOriginalPathCanReuseIt()
        {
            // Same path, different selfId: simulates parsing OriginalPath where the entity Id
            // is the leaf at the end (so it's filtered out) and parents differ from the new path.
            var ids = TestHarness.ParsePath("-1,1000,2000,3000", selfId: 3000);
            CollectionAssert.AreEqual(new[] { 2000, 1000 }, ids.ToList());

            // If selfId doesn't appear in the path, every positive id is retained.
            ids = TestHarness.ParsePath("-1,1000,2000,3000", selfId: 9999);
            CollectionAssert.AreEqual(new[] { 3000, 2000, 1000 }, ids.ToList());
        }

        /// <summary>
        /// Thin subclass that surfaces the protected static helper. Uses the unpublished webhook
        /// event because it has the smallest constructor footprint on the base class.
        /// </summary>
        private sealed class TestHarness : CustomContentUnpublishedWebhookEvent
        {
            private TestHarness() : base(
                Mock.Of<IWebhookFiringService>(),
                Mock.Of<IWebhookService>(),
                Mock.Of<IOptionsMonitor<WebhookSettings>>(),
                Mock.Of<IServerRoleAccessor>(),
                Mock.Of<IRelationService>(),
                Mock.Of<IApiContentRouteBuilder>(),
                Mock.Of<IVariationContextAccessor>(),
                Mock.Of<IPublishedSnapshotAccessor>(),
                Mock.Of<IDomainService>())
            {
            }

            public static IEnumerable<int> ParsePath(string path, int selfId)
                => ParseAncestorIdsDeepestFirst(path, selfId);
        }
    }
}
