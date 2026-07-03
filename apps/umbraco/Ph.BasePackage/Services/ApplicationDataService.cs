using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Caching.Memory;
using Ph.BasePackage.Core;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Temporarily stores application data in memory
    /// </summary>
    public sealed class ApplicationDataService : IApplicationDataService
    {
        private readonly IMemoryCache memoryCache;
        private readonly IHashCodeGenerator hashCodeGenerator;

        public ApplicationDataService(IMemoryCache memoryCache, IHashCodeGenerator hashCodeGenerator)
        {
            this.memoryCache = memoryCache;
            this.hashCodeGenerator = hashCodeGenerator;
        }

        public string StoreApplicationData(IApplyData data)
        {
            memoryCache.Set(data.ApplicationId, data, TimeSpan.FromMinutes(1));

            return hashCodeGenerator.CreateHashForObject(data);
        }

        public bool TryGetApplicationData(string applicationId, [NotNullWhen(returnValue: true)] out IApplyData? data)
        {
            var found = memoryCache.TryGetValue(applicationId, out data);

            if (found)
            {
                memoryCache.Remove(applicationId);
            }

            return found;
        }

        public bool ValidateChecksum(IApplyData applyData, string checksum)
        {
            var hash = hashCodeGenerator.CreateHashForObject(applyData);

            return hash == checksum;
        }
    }
}