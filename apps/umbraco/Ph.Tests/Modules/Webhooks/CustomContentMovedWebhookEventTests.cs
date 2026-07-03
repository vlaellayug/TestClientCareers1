using Microsoft.Extensions.Options;
using Moq;
using Ph.Modules.Webhooks.Content;
using Ph.Modules.Webhooks.Content.Models;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Events;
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
    /// Verifies that <see cref="CustomContentMovedWebhookEvent"/> resolves dynamic listing
    /// ancestors from both the post-move <c>Path</c> AND the captured <c>OriginalPath</c>.
    /// Without this, moving a blogPost from category A to category B left the listing under
    /// category A stale on the frontend (Dan's review comment on PR #131).
    /// </summary>
    [TestClass]
    public sealed class CustomContentMovedWebhookEventTests
    {
        // Tree shared across tests:
        //   root (1000)
        //     blog (2000)
        //       categoryA (3001)   <-- pre-move parent of blogPost
        //         blogPost (4000)
        //       categoryB (3002)   <-- post-move parent of blogPost
        private const int RootId = 1000;
        private const int BlogId = 2000;
        private const int CategoryAId = 3001;
        private const int CategoryBId = 3002;
        private const int BlogPostId = 4000;

        private static readonly Guid BlogKey = Guid.NewGuid();
        private static readonly Guid CategoryAKey = Guid.NewGuid();
        private static readonly Guid CategoryBKey = Guid.NewGuid();

        [TestMethod]
        public void GetAncestorIdChainsForListingLookup_AfterMoveNotification_YieldsBothChains()
        {
            var sut = CreateSut();
            var movedPost = CreateContent(BlogPostId, alias: "blogPost", path: $"-1,{RootId},{BlogId},{CategoryBId},{BlogPostId}");

            // Simulate the notification pipeline populating the AsyncLocal with the pre-move OriginalPath.
            var notification = new ContentMovedNotification(
                new MoveEventInfo<IContent>(movedPost, originalPath: $"-1,{RootId},{BlogId},{CategoryAId},{BlogPostId}", newParentId: CategoryBId),
                new EventMessages());
            _ = sut.InvokeGetEntitiesFromNotification(notification).ToList();

            var chains = sut.InvokeGetAncestorIdChainsForListingLookup(movedPost)
                .Select(c => c.ToArray())
                .ToList();

            Assert.AreEqual(2, chains.Count, "Expected two chains: the new Path and the captured OriginalPath.");
            CollectionAssert.AreEqual(new[] { CategoryBId, BlogId, RootId }, chains[0], "First chain should reflect the post-move parent (categoryB).");
            CollectionAssert.AreEqual(new[] { CategoryAId, BlogId, RootId }, chains[1], "Second chain should reflect the pre-move parent (categoryA).");
        }

        [TestMethod]
        public void GetAncestorIdChainsForListingLookup_WhenNotificationNotProcessed_YieldsOnlyCurrentPath()
        {
            // No notification has been fanned out, so OriginalPath isn't captured. We still want a
            // single usable chain so callers don't blow up if they reach in via a non-standard path.
            var sut = CreateSut();
            var post = CreateContent(BlogPostId, alias: "blogPost", path: $"-1,{RootId},{BlogId},{CategoryBId},{BlogPostId}");

            var chains = sut.InvokeGetAncestorIdChainsForListingLookup(post)
                .Select(c => c.ToArray())
                .ToList();

            Assert.AreEqual(1, chains.Count);
            CollectionAssert.AreEqual(new[] { CategoryBId, BlogId, RootId }, chains[0]);
        }

        [TestMethod]
        public void GetAncestorIdChainsForListingLookup_OnlyAttachesOriginalPathToMatchingEntity()
        {
            // If two entities are moved in one notification, each should get its own OriginalPath
            // and not pick up another entity's chain.
            var sut = CreateSut();
            var postA = CreateContent(BlogPostId, alias: "blogPost", path: $"-1,{RootId},{BlogId},{CategoryBId},{BlogPostId}");
            const int otherPostId = 4001;
            var postB = CreateContent(otherPostId, alias: "blogPost", path: $"-1,{RootId},{BlogId},{CategoryAId},{otherPostId}");

            var notification = new ContentMovedNotification(
                new[]
                {
                    new MoveEventInfo<IContent>(postA, originalPath: $"-1,{RootId},{BlogId},{CategoryAId},{BlogPostId}", newParentId: CategoryBId),
                    new MoveEventInfo<IContent>(postB, originalPath: $"-1,{RootId},{BlogId},{CategoryBId},{otherPostId}", newParentId: CategoryAId),
                },
                new EventMessages());
            _ = sut.InvokeGetEntitiesFromNotification(notification).ToList();

            var chainsA = sut.InvokeGetAncestorIdChainsForListingLookup(postA).Select(c => c.ToArray()).ToList();
            var chainsB = sut.InvokeGetAncestorIdChainsForListingLookup(postB).Select(c => c.ToArray()).ToList();

            // Each entity must get both of its own chains in the right slot (current first, original second).
            // Asserting both slots catches a regression that swaps the order or cross-wires entities.
            Assert.AreEqual(2, chainsA.Count);
            Assert.AreEqual(2, chainsB.Count);
            CollectionAssert.AreEqual(new[] { CategoryBId, BlogId, RootId }, chainsA[0], "postA moved into categoryB, so chain 0 is the new path.");
            CollectionAssert.AreEqual(new[] { CategoryAId, BlogId, RootId }, chainsA[1], "postA's original parent was categoryA, so chain 1 is the OriginalPath.");
            CollectionAssert.AreEqual(new[] { CategoryAId, BlogId, RootId }, chainsB[0], "postB moved into categoryA, so chain 0 is the new path.");
            CollectionAssert.AreEqual(new[] { CategoryBId, BlogId, RootId }, chainsB[1], "postB's original parent was categoryB, so chain 1 is the OriginalPath.");
        }

        [TestMethod]
        public void AddDynamicListingAncestors_AppendsBothOldAndNewListingParents_WithSharedBlogDedupedOnce()
        {
            // This is the regression Dan flagged: moving a blogPost between categories must invalidate
            // BOTH categories' listing pages (and the shared blog listing, deduped).
            var sut = CreateSut();
            var movedPost = CreateContent(BlogPostId, alias: "blogPost", path: $"-1,{RootId},{BlogId},{CategoryBId},{BlogPostId}");
            var notification = new ContentMovedNotification(
                new MoveEventInfo<IContent>(movedPost, originalPath: $"-1,{RootId},{BlogId},{CategoryAId},{BlogPostId}", newParentId: CategoryBId),
                new EventMessages());
            _ = sut.InvokeGetEntitiesFromNotification(notification).ToList();

            var contentCache = BuildContentCacheForFullTree();
            var referencedBy = new List<WebhookContentReference>();

            sut.InvokeAddDynamicListingAncestors(movedPost, contentCache, referencedBy, culture: null, allCultures: false);

            var keys = referencedBy.Select(r => r.Id).ToList();

            CollectionAssert.Contains(keys, CategoryBKey, "New parent category (categoryB) must be appended.");
            CollectionAssert.Contains(keys, CategoryAKey, "Original parent category (categoryA) must be appended - this is the bug Dan flagged.");
            CollectionAssert.Contains(keys, BlogKey, "Shared blog ancestor must be appended.");
            Assert.AreEqual(1, keys.Count(k => k == BlogKey), "Blog ancestor must be deduped across chains.");
            Assert.AreEqual(3, keys.Count, "Expected exactly three appended references (blog, categoryA, categoryB).");
        }

        [TestMethod]
        public void AddDynamicListingAncestors_ContentTypeNotInMap_AppendsNothing()
        {
            // Sanity check: types outside DynamicListingDependencies don't get spurious ancestors.
            var sut = CreateSut();
            var page = CreateContent(BlogPostId, alias: "genericPage", path: $"-1,{RootId},{BlogId},{CategoryBId},{BlogPostId}");
            var notification = new ContentMovedNotification(
                new MoveEventInfo<IContent>(page, originalPath: $"-1,{RootId},{BlogId},{CategoryAId},{BlogPostId}", newParentId: CategoryBId),
                new EventMessages());
            _ = sut.InvokeGetEntitiesFromNotification(notification).ToList();

            var contentCache = BuildContentCacheForFullTree();
            var referencedBy = new List<WebhookContentReference>();

            sut.InvokeAddDynamicListingAncestors(page, contentCache, referencedBy, culture: null, allCultures: false);

            Assert.AreEqual(0, referencedBy.Count);
        }

        private static TestableMovedEvent CreateSut() => new();

        private static IContent CreateContent(int id, string alias, string path)
        {
            var contentType = new Mock<ISimpleContentType>();
            contentType.SetupGet(x => x.Alias).Returns(alias);

            var content = new Mock<IContent>();
            content.SetupGet(x => x.Id).Returns(id);
            content.SetupGet(x => x.Path).Returns(path);
            content.SetupGet(x => x.ContentType).Returns(contentType.Object);
            return content.Object;
        }

        private static IPublishedContent CreatePublishedContent(int id, Guid key, string alias, string name)
        {
            var contentType = new Mock<IPublishedContentType>();
            contentType.SetupGet(x => x.Alias).Returns(alias);

            var content = new Mock<IPublishedContent>();
            content.SetupGet(x => x.Id).Returns(id);
            content.SetupGet(x => x.Key).Returns(key);
            content.SetupGet(x => x.Name).Returns(name);
            content.SetupGet(x => x.ContentType).Returns(contentType.Object);
            content.SetupGet(x => x.Cultures).Returns(new Dictionary<string, PublishedCultureInfo>());
            return content.Object;
        }

        private static IPublishedContentCache BuildContentCacheForFullTree()
        {
            var blog = CreatePublishedContent(BlogId, BlogKey, alias: "blog", name: "Blog");
            var categoryA = CreatePublishedContent(CategoryAId, CategoryAKey, alias: "blogCategory", name: "Category A");
            var categoryB = CreatePublishedContent(CategoryBId, CategoryBKey, alias: "blogCategory", name: "Category B");

            var cache = new Mock<IPublishedContentCache>();
            cache.Setup(c => c.GetById(BlogId)).Returns(blog);
            cache.Setup(c => c.GetById(CategoryAId)).Returns(categoryA);
            cache.Setup(c => c.GetById(CategoryBId)).Returns(categoryB);
            // Root and any unknown id resolve to null so traversal short-circuits past them.
            return cache.Object;
        }

        /// <summary>
        /// Surfaces the protected hooks we care about so tests can drive them without invoking
        /// the full webhook firing pipeline.
        /// </summary>
        private sealed class TestableMovedEvent : CustomContentMovedWebhookEvent
        {
            public TestableMovedEvent() : base(
                Mock.Of<IWebhookFiringService>(),
                Mock.Of<IWebhookService>(),
                Mock.Of<IOptionsMonitor<WebhookSettings>>(),
                Mock.Of<IServerRoleAccessor>(),
                Mock.Of<IRelationService>(),
                Mock.Of<IApiContentRouteBuilder>(),
                Mock.Of<IVariationContextAccessor>(),
                Mock.Of<IPublishedUrlProvider>(),
                Mock.Of<IUmbracoContextFactory>(),
                Mock.Of<IPublishedSnapshotAccessor>(),
                Mock.Of<IDomainService>())
            {
            }

            public IEnumerable<IContent> InvokeGetEntitiesFromNotification(ContentMovedNotification notification)
                => GetEntitiesFromNotification(notification);

            public IEnumerable<IEnumerable<int>> InvokeGetAncestorIdChainsForListingLookup(IContentBase entity)
                => GetAncestorIdChainsForListingLookup(entity);

            public void InvokeAddDynamicListingAncestors(
                IContentBase entity,
                IPublishedContentCache contentCache,
                List<WebhookContentReference> referencedBy,
                string? culture,
                bool allCultures)
                => AddDynamicListingAncestors(entity, contentCache, referencedBy, culture, allCultures);
        }
    }
}
