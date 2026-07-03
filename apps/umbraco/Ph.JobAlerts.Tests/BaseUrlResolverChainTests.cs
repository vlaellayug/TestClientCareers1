using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.JobAlerts.Services;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Pins the priority order of the <see cref="BaseUrlResolver"/> fallback chain. Per-parsing edge cases are
    /// covered by <see cref="BaseUrlParsingTests"/>; this file is specifically about which source wins when
    /// multiple are present.
    /// </summary>
    /// <remarks>
    /// The Umbraco content/domain paths (steps 3 and 4) aren't easily unit-testable without standing up an
    /// Umbraco context; covering those is integration territory. These tests prove that when steps 1 or 2
    /// resolve, the resolver short-circuits and never reaches the content layer.
    /// </remarks>
    [TestClass]
    public class BaseUrlResolverChainTests
    {
        private static BaseUrlResolver BuildResolver(
            string? siteBaseUrl = null,
            string? umbracoApplicationUrl = null,
            Mock<IDomainService>? domainService = null,
            Mock<ISiteService>? siteService = null,
            Mock<IUmbracoContextFactory>? umbracoContextFactory = null)
        {
            var jobAlertConfig = Options.Create(new JobAlertConfig { SiteBaseUrl = siteBaseUrl });

            var webRoutingMonitor = new Mock<IOptionsMonitor<WebRoutingSettings>>();
            webRoutingMonitor.Setup(x => x.CurrentValue)
                .Returns(new WebRoutingSettings { UmbracoApplicationUrl = umbracoApplicationUrl! });

            return new BaseUrlResolver(
                jobAlertConfig,
                webRoutingMonitor.Object,
                (domainService ?? new Mock<IDomainService>()).Object,
                (siteService ?? new Mock<ISiteService>()).Object,
                (umbracoContextFactory ?? new Mock<IUmbracoContextFactory>()).Object,
                Mock.Of<ILogger<BaseUrlResolver>>());
        }

        [TestMethod]
        public void Resolve_SiteBaseUrlSet_WinsAndShortCircuits()
        {
            var domainService = new Mock<IDomainService>();
            var siteService = new Mock<ISiteService>();
            var contextFactory = new Mock<IUmbracoContextFactory>();

            var resolver = BuildResolver(
                siteBaseUrl: "https://override.example.com",
                umbracoApplicationUrl: "https://umbraco-setting.example.com",
                domainService: domainService,
                siteService: siteService,
                umbracoContextFactory: contextFactory);

            var result = resolver.Resolve();

            Assert.IsNotNull(result);
            Assert.AreEqual("override.example.com", result.Host);

            // None of the lower-priority sources should have been consulted.
            domainService.Verify(x => x.GetAssignedDomains(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
            siteService.Verify(x => x.GetHomePage(), Times.Never);
            contextFactory.Verify(x => x.EnsureUmbracoContext(), Times.Never);
        }

        [TestMethod]
        public void Resolve_SiteBaseUrlUnset_FallsThroughToUmbracoApplicationUrl()
        {
            var domainService = new Mock<IDomainService>();
            var siteService = new Mock<ISiteService>();
            var contextFactory = new Mock<IUmbracoContextFactory>();

            var resolver = BuildResolver(
                siteBaseUrl: null,
                umbracoApplicationUrl: "https://umbraco-setting.example.com",
                domainService: domainService,
                siteService: siteService,
                umbracoContextFactory: contextFactory);

            var result = resolver.Resolve();

            Assert.IsNotNull(result);
            Assert.AreEqual("umbraco-setting.example.com", result.Host);

            // Step 2 resolved — steps 3 and 4 should not have been touched.
            domainService.Verify(x => x.GetAssignedDomains(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
            siteService.Verify(x => x.GetHomePage(), Times.Never);
            contextFactory.Verify(x => x.EnsureUmbracoContext(), Times.Never);
        }

        [TestMethod]
        public void Resolve_SiteBaseUrlWhitespace_TreatedAsUnsetAndFallsThrough()
        {
            // Operators sometimes "blank out" a config value by leaving whitespace rather than removing the key.
            // That shouldn't break the fallback chain.
            var resolver = BuildResolver(
                siteBaseUrl: "   ",
                umbracoApplicationUrl: "https://umbraco-setting.example.com");

            var result = resolver.Resolve();

            Assert.IsNotNull(result);
            Assert.AreEqual("umbraco-setting.example.com", result.Host);
        }

        [TestMethod]
        public void Resolve_SiteBaseUrlJunk_FallsThroughToUmbracoApplicationUrl()
        {
            // SiteBaseUrl set to something unparseable (typo, "TODO", etc.) shouldn't take priority over a
            // valid UmbracoApplicationUrl — that would silently break email links.
            var resolver = BuildResolver(
                siteBaseUrl: "not a url",
                umbracoApplicationUrl: "https://umbraco-setting.example.com");

            var result = resolver.Resolve();

            Assert.IsNotNull(result);
            Assert.AreEqual("umbraco-setting.example.com", result.Host);
        }
    }
}
