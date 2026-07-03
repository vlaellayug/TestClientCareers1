using Moq;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public sealed class ContentApiTestAssembly
    {
        [AssemblyInitialize]
        public static void AssemblyInitialize(TestContext _)
        {
            StaticServiceProvider.Instance = ContentApiTestServices.CreateStaticServiceProvider(Mock.Of<IVariationContextAccessor>());
        }
    }

    internal static class ContentApiTestServices
    {
        public static IServiceProvider CreateStaticServiceProvider(IVariationContextAccessor variationContextAccessor)
        {
            return new TestStaticServiceProvider(variationContextAccessor);
        }

        private sealed class TestStaticServiceProvider : IServiceProvider
        {
            private readonly IVariationContextAccessor variationContextAccessor;
            private readonly System.Collections.Concurrent.ConcurrentDictionary<Type, object> cache = new();

            public TestStaticServiceProvider(IVariationContextAccessor variationContextAccessor)
            {
                this.variationContextAccessor = variationContextAccessor;
            }

            public object? GetService(Type serviceType)
            {
                if (serviceType == typeof(IVariationContextAccessor))
                {
                    return variationContextAccessor;
                }

                return cache.GetOrAdd(serviceType, t =>
                {
                    if (!t.IsInterface)
                    {
                        return null!;
                    }

                    var mockType = typeof(Mock<>).MakeGenericType(t);
                    var mock = (Mock)Activator.CreateInstance(mockType)!;
                    return mock.Object;
                });
            }
        }
    }
}
