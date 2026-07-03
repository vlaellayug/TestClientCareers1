using Google.Cloud.Talent.V4;
using Grpc.Core;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Service for dealing with GTS companies
    /// </summary>
    public sealed class GtsCompanyService
    {
        private readonly IOptions<GtsConfig> config;
        private readonly GtsClientBuilderService clientBuilderService;
        private readonly ILogger<GtsCompanyService> logger;
        private readonly IMemoryCache memoryCache;

        private const string GtsCachePrefix = "Ph.GTS:"; // overall prefix for cache keys

        // === Static Keys (Used for single, well-known items) ===
        private const string DefaultCompanyCacheKey = $"{GtsCachePrefix}DefaultCompany";
        private const string DefaultTenantCompanyListCacheKey = $"{GtsCachePrefix}DefaultTenantCompanyList";

        // === Base Keys (Used as a prefix for dynamic keys, e.g., + companyName) ===
        private const string CompanyObjectCacheKeyBase = $"{GtsCachePrefix}CompanyObject:";
        private const string CompanyNameStringCacheKeyBase = $"{GtsCachePrefix}CompanyNameString:";

        // This is the key used to store the cancellation token source *itself* in the cache (used to clear cache)
        private static string GtsCacheTokenKey => $"_token_{GtsCachePrefix}";

        public GtsCompanyService(IOptions<GtsConfig> gtsConfig, GtsClientBuilderService clientBuilderService, ILogger<GtsCompanyService> logger, IMemoryCache memoryCache)
        {
            this.config = gtsConfig ?? throw new NullReferenceException(nameof(gtsConfig));
            this.clientBuilderService = clientBuilderService ?? throw new NullReferenceException(nameof(clientBuilderService));
            this.logger = logger ?? throw new NullReferenceException(nameof(logger));
            this.memoryCache = memoryCache ?? throw new NullReferenceException(nameof(memoryCache));
        }

        /// <summary>
        /// Lists all companies that match the given request
        /// </summary>
        /// <param name="request">The listing request</param>
        /// <returns>A list of companies</returns>
        public async Task<List<Company>> ListCompaniesAsync(ListCompaniesRequest request, CancellationToken cancellationToken = default)
        {
            var companyClient = await clientBuilderService.GetCompanyServiceClientAsync(cancellationToken);

            var companies = await companyClient.ListCompaniesAsync(request).ToListAsync(cancellationToken: cancellationToken);

            logger.LogDebug("Call to list companies for {request} returned {count} companies", request, companies.Count);

            return companies;
        }

        /// <summary>
        /// Lists all companies in a tenant
        /// </summary>
        /// <param name="parentTenant">The parent tenant under which the companies reside</param>
        /// <param name="requireOpenJobs">If true, only includes companies that have open jobs, otherwise returns all companies. Defaults to false.</param>
        /// <returns>A list of companies in the tenant</returns>
        public async Task<List<Company>> ListCompaniesInTenantAsync(TenantName parentTenant, bool requireOpenJobs = false, CancellationToken cancellationToken = default)
        {
            var request = new ListCompaniesRequest()
            {
                ParentAsTenantName = parentTenant,
                RequireOpenJobs = requireOpenJobs
            };

            return await ListCompaniesAsync(request, cancellationToken);
        }

        /// <summary>
        /// Lists all companies in the default tenant
        /// </summary>
        /// <param name="requireOpenJobs">If true, only includes companies that have open jobs, otherwise returns all companies. Defaults to false.</param>
        /// <returns>A list of companies in the default tenant</returns>
        public async Task<List<Company>> ListCompaniesInDefaultTenantAsync(bool requireOpenJobs = false, CancellationToken cancellationToken = default)
        {
            return await ListCompaniesInTenantAsync(config.Value.TenantName, requireOpenJobs, cancellationToken);
        }

        /// <summary>
        /// Creates a new company from the request
        /// </summary>
        /// <param name="request">The create company request</param>
        /// <returns>A new company</returns>
        public async Task<Company> CreateCompanyAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default)
        {
            var companyClient = await clientBuilderService.GetCompanyServiceClientAsync(cancellationToken);

            var company = await companyClient.CreateCompanyAsync(request, cancellationToken);

            logger.LogInformation("GTS: Created new company {company} in tenant {tenant}", company, request.Parent ?? request.ParentAsTenantName.ToString());

            ClearCache();

            return company;
        }

        /// <summary>
        /// Creates a company in the given tenant
        /// </summary>
        /// <param name="company">The company to create</param>
        /// <param name="parentTenant">The tenant to create it within</param>
        /// <returns>A new company</returns>
        public async Task<Company> CreateCompanyAsync(Company company, TenantName parentTenant, CancellationToken cancellationToken = default)
        {
            var request = new CreateCompanyRequest()
            {
                Company = company,
                ParentAsTenantName = parentTenant
            };

            return await CreateCompanyAsync(request, cancellationToken);
        }

        /// <summary>
        /// Creates a company in the default tenant
        /// </summary>
        /// <param name="company">The company to create</param>
        public async Task<Company> CreateCompanyInDefaultTenantAsync(Company company, CancellationToken cancellationToken = default)
        {
            var request = new CreateCompanyRequest()
            {
                Company = company,
                ParentAsTenantName = config.Value.TenantName
            };

            return await CreateCompanyAsync(request, cancellationToken);
        }

        /// <summary>
        /// Deletes a company
        /// </summary>
        /// <param name="request">The deletion request</param>
        public async Task DeleteCompanyAsync(DeleteCompanyRequest request, CancellationToken cancellationToken = default)
        {
            var companyClient = await clientBuilderService.GetCompanyServiceClientAsync(cancellationToken);

            await companyClient.DeleteCompanyAsync(request, cancellationToken);

            ClearCache();

            logger.LogInformation("GTS: Deleted company {company}", request.Name);
        }

        /// <summary>
        /// Delets a company by name
        /// </summary>
        /// <param name="companyName">The company name</param>
        public async Task DeleteCompanyAsync(CompanyName companyName, CancellationToken cancellationToken = default)
        {
            var request = new DeleteCompanyRequest()
            {
                CompanyName = companyName
            };

            await DeleteCompanyAsync(request, cancellationToken);
        }

        /// <summary>
        /// Gets a company by name
        /// </summary>
        /// <param name="companyName">The company name</param>
        /// <returns></returns>
        public async Task<Company?> GetCompanyAsync(CompanyName companyName, CancellationToken cancellationToken = default)
        {
            try
            {
                var companyClient = await clientBuilderService.GetCompanyServiceClientAsync(cancellationToken);

                return await companyClient.GetCompanyAsync(companyName, cancellationToken);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                logger.LogWarning(ex, "GTS: Could not retrieve the company {company} as Not Found (404)", companyName);
                return null;
            }
        }

        /// <summary>
        /// Gets the default company
        /// </summary>
        /// <param name="useCache">Whether to use the cache (default is true)</param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<Company> GetDefaultCompanyAsync(bool useCache = true, CancellationToken cancellationToken = default)
        {
            if (!useCache)
            {
                return await GetTheCompany(cancellationToken);
            }

            var cts = GetOrCreateGtsTokenSource();

            var company = await memoryCache.GetOrCreateAsync(DefaultCompanyCacheKey,
            cacheEntry =>
            {
                cacheEntry.AbsoluteExpiration = DateTimeOffset.UtcNow.AddHours(1);
                cacheEntry.AddExpirationToken(new CancellationChangeToken(cts.Token));
                return GetTheCompany(cancellationToken);
            });

            return company ?? throw new InvalidOperationException("The default company cannot be retrieved - please check GTS config!");

            async Task<Company> GetTheCompany(CancellationToken cancellationToken)
            {
                return await GetCompanyAsync(config.Value.DefaultCompanyName, cancellationToken: cancellationToken) ?? throw new InvalidOperationException("The default company cannot be retrieved - please check GTS config!");
            }
        }

        /// <summary>
        /// Looks up a company name asynchronously or creates if it doesn't exists
        /// </summary>
        /// <param name="companyName">The public-facing name</param>
        /// <param name="useCache">Whether to use the cache (default is true)</param>
        /// <returns>The GTS company</returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<Company> LookUpCompanyNameOrCreateAsync(string companyName, bool useCache = true, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(companyName))
                throw new ArgumentException("Company name cannot be null or empty.", nameof(companyName));

            if (!useCache)
            {
                return await LookUpNameOrCreate(cancellationToken);
            }

            var cts = GetOrCreateGtsTokenSource();

            var company = await memoryCache.GetOrCreateAsync($"{CompanyObjectCacheKeyBase}{companyName}",
            cacheEntry =>
            {
                cacheEntry.AbsoluteExpiration = DateTimeOffset.UtcNow.AddHours(1);
                cacheEntry.AddExpirationToken(new CancellationChangeToken(cts.Token));
                return LookUpNameOrCreate(cancellationToken);
            });

            return company ?? throw new InvalidOperationException("The company cannot be retrieved - please check GTS config!");

            async Task<Company> LookUpNameOrCreate(CancellationToken cancellationToken)
            {
                // Get the CACHED list
                var companies = await GetCachedDefaultTenantCompaniesAsync(cancellationToken);

                // Find from the list
                var company = companies.FirstOrDefault(a => a.DisplayName.InvariantEquals(companyName));

                // Create if not found
                company ??= await CreateCompanyInDefaultTenantAsync(new Company() { DisplayName = companyName, ExternalId = companyName }, cancellationToken);

                return company;
            }
        }

        /// <summary>
        /// Looks up a company name asynchronously to get the GTS identifier for it
        /// </summary>
        /// <param name="company">The public-facing name</param>
        /// <param name="useCache">Whether to use the cache (default is true)</param>
        /// <returns>The GTS name (or an empty string if not found)</returns>
        public async Task<string> LookupCompanyNameAsync(string company, bool useCache = true, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(company))
            {
                return string.Empty;
            }

            if (useCache)
            {
                var cts = GetOrCreateGtsTokenSource();

                return await memoryCache.GetOrCreateAsync($"{CompanyNameStringCacheKeyBase}{company}",
                    cacheEntry =>
                    {
                        cacheEntry.AbsoluteExpiration = DateTimeOffset.UtcNow.AddHours(1);
                        cacheEntry.AddExpirationToken(new CancellationChangeToken(cts.Token));
                        return LookUpNameAsync(cancellationToken);
                    }) ?? "";
            }
            else
            {
                return await LookUpNameAsync(cancellationToken);
            }

            async Task<string> LookUpNameAsync(CancellationToken cancellationToken)
            {
                // Get the CACHED list
                var companies = await GetCachedDefaultTenantCompaniesAsync(cancellationToken);

                // Find from the list and return the name
                return companies.FirstOrDefault(a => a.DisplayName.InvariantEquals(company))?.Name ?? string.Empty;
            }
        }

        /// <summary>
        /// Clears all cache entries starting with the "Ph.GTS:" prefix.
        /// </summary>
        public void ClearCache()
        {
            if (memoryCache.TryGetValue(GtsCacheTokenKey, out CancellationTokenSource? cts) && cts is not null)
            {
                cts.Cancel();
                cts.Dispose();
                memoryCache.Remove(GtsCacheTokenKey);
            }
        }

        /// <summary>
        /// Gets the list of ALL companies in the default tenant, using the cache.
        /// </summary>
        private async Task<List<Company>> GetCachedDefaultTenantCompaniesAsync(CancellationToken cancellationToken)
        {
            var cts = GetOrCreateGtsTokenSource();

            var companies = await memoryCache.GetOrCreateAsync(DefaultTenantCompanyListCacheKey, cacheEntry =>
            {
                logger.LogDebug("Cache miss for {cacheKey}, fetching from API.", DefaultTenantCompanyListCacheKey);
                cacheEntry.AbsoluteExpiration = DateTimeOffset.UtcNow.AddHours(1);
                cacheEntry.AddExpirationToken(new CancellationChangeToken(cts.Token));

                // This is the factory method that does the API call
                return ListCompaniesInDefaultTenantAsync(cancellationToken: cancellationToken);
            });

            // The '??' handles a null list being cached, which shouldn't happen
            return companies ?? [];
        }

        /// <summary>
        /// Gets or creates the CancellationTokenSource used to invalidate all cache entries with the "Ph.GTS:" prefix.
        /// </summary>
        private CancellationTokenSource GetOrCreateGtsTokenSource()
        {
            // Check if the key is NOT found OR if the value found IS null
            if (!memoryCache.TryGetValue(GtsCacheTokenKey, out CancellationTokenSource? cts) || cts is null)
            {
                // Token source doesn't exist or is null, so create a new one
                cts = new CancellationTokenSource();

                // Store it in the cache with high priority so it doesn't get evicted
                var options = new MemoryCacheEntryOptions().SetPriority(CacheItemPriority.NeverRemove);

                memoryCache.Set(GtsCacheTokenKey, cts, options);
            }

            return cts;
        }
    }
}
