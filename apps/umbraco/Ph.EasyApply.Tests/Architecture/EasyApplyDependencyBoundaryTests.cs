using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ph.Ats.MockAts.EasyApply;
using Ph.EasyApply.Abstractions.Services;
using Ph.Import.Ats.FakeAts;
using Ph.Import.Ats.FakeAts.EasyApply;
using Umbraco.Cms.Core.Composing;

namespace Ph.EasyApply.Tests.Architecture
{
    [TestClass]
    public class EasyApplyDependencyBoundaryTests
    {
        [TestMethod]
        public void EasyApplyProject_DoesNotReferenceAtsProjects()
        {
            var projectFile = Path.Combine(FindRepoRoot(), "Ph.EasyApply", "Ph.EasyApply.csproj");
            var projectXml = File.ReadAllText(projectFile);

            Assert.IsFalse(projectXml.Contains("Ph.Ats.", StringComparison.Ordinal), "Ph.EasyApply.csproj should not reference Ph.Ats.* projects.");
        }

        [TestMethod]
        public void EasyApplySourceFiles_DoNotImportAtsNamespaces()
        {
            var easyApplyDirectory = Path.Combine(FindRepoRoot(), "Ph.EasyApply");
            var offendingFiles = Directory
                .EnumerateFiles(easyApplyDirectory, "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                .Where(path => File.ReadLines(path).Any(line => line.TrimStart().StartsWith("using Ph.Ats.", StringComparison.Ordinal)))
                .Select(path => Path.GetRelativePath(easyApplyDirectory, path))
                .ToArray();

            CollectionAssert.AreEqual(Array.Empty<string>(), offendingFiles);
        }

        [TestMethod]
        public void FakeAtsComposer_RegistersOneEasyApplyAdapterAndSource()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();
            var builder = new Mock<IUmbracoBuilder>();

            builder.SetupGet(x => x.Services).Returns(services);
            builder.SetupGet(x => x.Config).Returns(configuration);

            new FakeImportComposer().Compose(builder.Object);

            var adapters = services.Where(x => x.ServiceType == typeof(IApplicationProviderAdapter)).ToArray();
            var sources = services.Where(x => x.ServiceType == typeof(IApplicationFormSource)).ToArray();

            Assert.HasCount(1, adapters);
            Assert.AreEqual(typeof(MockApplicationProviderAdapter), adapters[0].ImplementationType);
            Assert.HasCount(1, sources);
            Assert.AreEqual(typeof(MockAzureApplicationFormSource), sources[0].ImplementationType);
        }

        private static string FindRepoRoot()
        {
            var current = new DirectoryInfo(AppContext.BaseDirectory);

            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "Ph.EasyApply", "Ph.EasyApply.csproj")))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new DirectoryNotFoundException("Could not find the repository root.");
        }
    }
}
