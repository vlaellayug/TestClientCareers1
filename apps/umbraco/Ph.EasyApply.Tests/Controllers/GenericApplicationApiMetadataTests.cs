using System.Reflection;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Ph.EasyApply.Api;
using Ph.EasyApply.Api.Attributes;
using Ph.EasyApply.Api.Controllers;
using Ph.EasyApply.Api.Models;

namespace Ph.EasyApply.Tests.Controllers
{
    [TestClass]
    public sealed class GenericApplicationApiMetadataTests
    {
        [TestMethod]
        public void ApplicationFormController_UsesVersionedApplicationRoute()
        {
            var controllerType = typeof(ApplicationFormApiController);

            var route = controllerType.GetCustomAttribute<VersionedApplicationApiRouteAttribute>();
            var apiVersion = controllerType.GetCustomAttribute<ApiVersionAttribute>();
            var explorerSettings = controllerType.GetCustomAttribute<ApiExplorerSettingsAttribute>();

            Assert.IsNotNull(route);
            Assert.AreEqual("jobsapi/v{version:apiVersion}/application", route.Template);
            Assert.IsNotNull(apiVersion);
            CollectionAssert.AreEqual(new[] { ApplicationApiConstants.Version.V1 }, apiVersion.Versions.Select(x => x.ToString()).ToArray());
            Assert.IsNotNull(explorerSettings);
            Assert.AreEqual(ApplicationApiConstants.RouteGroup.Application, explorerSettings.GroupName);
        }

        [TestMethod]
        public void ApplicationFormController_GetForm_UsesShortResponseCache()
        {
            var method = typeof(ApplicationFormApiController).GetMethod(nameof(ApplicationFormApiController.GetForm));

            Assert.IsNotNull(method);

            var responseCache = method.GetCustomAttribute<ResponseCacheAttribute>();

            Assert.IsNotNull(responseCache);
            Assert.AreEqual(600, responseCache.Duration);
            Assert.AreEqual(ResponseCacheLocation.Any, responseCache.Location);
            Assert.AreEqual(HeaderNames.AcceptLanguage, responseCache.VaryByHeader);
        }

        [TestMethod]
        public void ApplicationLookupController_UsesVersionedApplicationRoute()
        {
            var controllerType = typeof(ApplicationLookupApiController);

            var route = controllerType.GetCustomAttribute<VersionedApplicationApiRouteAttribute>();
            var apiVersion = controllerType.GetCustomAttribute<ApiVersionAttribute>();
            var explorerSettings = controllerType.GetCustomAttribute<ApiExplorerSettingsAttribute>();

            Assert.IsNotNull(route);
            Assert.AreEqual("jobsapi/v{version:apiVersion}/application", route.Template);
            Assert.IsNotNull(apiVersion);
            CollectionAssert.AreEqual(new[] { ApplicationApiConstants.Version.V1 }, apiVersion.Versions.Select(x => x.ToString()).ToArray());
            Assert.IsNotNull(explorerSettings);
            Assert.AreEqual(ApplicationApiConstants.RouteGroup.Application, explorerSettings.GroupName);
        }

        [TestMethod]
        public void ApplicationSubmissionController_UsesVersionedApplicationRoute()
        {
            var controllerType = typeof(ApplicationSubmissionApiController);

            var route = controllerType.GetCustomAttribute<VersionedApplicationApiRouteAttribute>();
            var apiVersion = controllerType.GetCustomAttribute<ApiVersionAttribute>();
            var explorerSettings = controllerType.GetCustomAttribute<ApiExplorerSettingsAttribute>();

            Assert.IsNotNull(route);
            Assert.AreEqual("jobsapi/v{version:apiVersion}/application", route.Template);
            Assert.IsNotNull(apiVersion);
            CollectionAssert.AreEqual(new[] { ApplicationApiConstants.Version.V1 }, apiVersion.Versions.Select(x => x.ToString()).ToArray());
            Assert.IsNotNull(explorerSettings);
            Assert.AreEqual(ApplicationApiConstants.RouteGroup.Application, explorerSettings.GroupName);
        }

        [TestMethod]
        public void GenericCvParserController_UsesVersionedParseRoute()
        {
            var controllerType = typeof(CvParserApiController);

            var route = controllerType.GetCustomAttribute<VersionedApplicationApiRouteAttribute>();
            var apiVersion = controllerType.GetCustomAttribute<ApiVersionAttribute>();
            var explorerSettings = controllerType.GetCustomAttribute<ApiExplorerSettingsAttribute>();

            Assert.IsNotNull(route);
            Assert.AreEqual("jobsapi/v{version:apiVersion}/parse", route.Template);
            Assert.IsNotNull(apiVersion);
            CollectionAssert.AreEqual(new[] { ApplicationApiConstants.Version.V1 }, apiVersion.Versions.Select(x => x.ToString()).ToArray());
            Assert.IsNotNull(explorerSettings);
            Assert.AreEqual(ApplicationApiConstants.RouteGroup.Application, explorerSettings.GroupName);
        }

        [TestMethod]
        public void MockApplicationController_UsesVersionedDevRoute()
        {
            var controllerType = typeof(MockApplicationApiController);

            var route = controllerType.GetCustomAttribute<VersionedApplicationApiRouteAttribute>();
            var apiVersion = controllerType.GetCustomAttribute<ApiVersionAttribute>();
            var explorerSettings = controllerType.GetCustomAttribute<ApiExplorerSettingsAttribute>();

            Assert.IsNotNull(route);
            Assert.AreEqual("jobsapi/v{version:apiVersion}/application/dev", route.Template);
            Assert.IsNotNull(apiVersion);
            CollectionAssert.AreEqual(new[] { ApplicationApiConstants.Version.V1 }, apiVersion.Versions.Select(x => x.ToString()).ToArray());
            Assert.IsNotNull(explorerSettings);
            Assert.AreEqual(ApplicationApiConstants.RouteGroup.Application, explorerSettings.GroupName);
        }

        [TestMethod]
        public void CrmCandidateController_UsesVersionedCrmRoute()
        {
            var controllerType = typeof(CrmCandidateApiController);

            var route = controllerType.GetCustomAttribute<VersionedApplicationApiRouteAttribute>();
            var apiVersion = controllerType.GetCustomAttribute<ApiVersionAttribute>();
            var explorerSettings = controllerType.GetCustomAttribute<ApiExplorerSettingsAttribute>();

            Assert.IsNotNull(route);
            Assert.AreEqual("jobsapi/v{version:apiVersion}/application/crm", route.Template);
            Assert.IsNotNull(apiVersion);
            CollectionAssert.AreEqual(new[] { ApplicationApiConstants.Version.V1 }, apiVersion.Versions.Select(x => x.ToString()).ToArray());
            Assert.IsNotNull(explorerSettings);
            Assert.AreEqual(ApplicationApiConstants.RouteGroup.Application, explorerSettings.GroupName);
        }

        [TestMethod]
        public void GetAntiforgeryToken_UsesNamedResponseContract()
        {
            var method = typeof(ApplicationSubmissionApiController).GetMethod(nameof(ApplicationSubmissionApiController.GetAntiforgeryToken));

            Assert.IsNotNull(method);

            var producesResponse = method.GetCustomAttribute<ProducesResponseTypeAttribute>();

            Assert.IsNotNull(producesResponse);
            Assert.AreEqual(typeof(AntiforgeryTokenResponse), producesResponse.Type);
            Assert.AreEqual(typeof(ActionResult<AntiforgeryTokenResponse>), method.ReturnType);
        }
    }
}
