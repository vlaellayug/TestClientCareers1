using Google.Api.Gax.Grpc;
using Google.Cloud.Talent.V4;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Used for query and modifying GTS tenants
    /// </summary>
    public sealed class GtsTenantService
    {
        private readonly IOptions<GtsConfig> config;
        private readonly GtsClientBuilderService clientBuilderService;
        private readonly ILogger<GtsTenantService> logger;

        public GtsTenantService(IOptions<GtsConfig> gtsConfig, GtsClientBuilderService clientBuilderService, ILogger<GtsTenantService> logger)
        {
            this.config = gtsConfig;
            this.clientBuilderService = clientBuilderService;
            this.logger = logger;
        }

        /// <summary>
        /// Lists all tenants matching the request
        /// </summary>
        /// <param name="request">The tenant listing request</param>
        /// <returns>A list of tenants</returns>
        public async Task<List<Tenant>> ListTenantsAsync(ListTenantsRequest request, CancellationToken cancellationToken = default)
        {
            var tenantClient = await clientBuilderService.GetTenantServiceClientAsync(cancellationToken);

            var callSettings = CallSettings.FromCancellationToken(cancellationToken);

            var response = await tenantClient.ListTenantsAsync(request, callSettings).ToListAsync(cancellationToken: cancellationToken);

            logger.LogDebug("GTS: List Tenants called for {project} returned {results} results", request.Parent, response.Count);

            return response;
        }

        /// <summary>
        /// Lists all the tenants in the current project
        /// </summary>
        /// <returns>A list of tenants in the project</returns>
        public async Task<List<Tenant>> ListTenantsAsync(CancellationToken cancellationToken = default)
        {
            var request = new ListTenantsRequest()
            {
                ParentAsProjectName = this.config.Value.ProjectName
            };

            return await ListTenantsAsync(request, cancellationToken);
        }

        /// <summary>
        /// Gets a tenant for a given request
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A tenant if a match; otherwise null if not found</returns>
        public async Task<Tenant?> GetTenantAsync(GetTenantRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var tenantClient = await clientBuilderService.GetTenantServiceClientAsync(cancellationToken);
                return await tenantClient.GetTenantAsync(request, cancellationToken);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                logger.LogWarning(ex, "GTS: Could not retrieve the tenant {tenant} as Not Found (404)", request.Name ?? request.TenantName.ToString());
                return null;
            }
        }

        /// <summary>
        /// Gets a tenant by the tenant name object
        /// </summary>
        /// <param name="name">The name object</param>
        /// <returns>A tenant if a match; otherwise null if not found</returns>
        public async Task<Tenant?> GetTenantAsync(TenantName name, CancellationToken cancellationToken = default)
        {
            var request = new GetTenantRequest()
            {
                TenantName = name
            };

            return await GetTenantAsync(request, cancellationToken);
        }

        /// <summary>
        /// Gets a tenant by it's tenant Id
        /// </summary>
        /// <param name="tenantId">The Id string</param>
        /// <returns>A tenant if a match; otherwise null if not found</returns>
        public async Task<Tenant?> GetTenantByIdAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            var request = new GetTenantRequest()
            {
                TenantName = TenantName.FromProjectTenant(this.config.Value.ProjectId, tenantId)
            };

            return await GetTenantAsync(request, cancellationToken);
        }

        /// <summary>
        /// Gets the default tenant for the project, as defined in the config
        /// </summary>
        /// <returns>A tenant if a match; otherwise null if not found</returns>
        public async Task<Tenant?> GetDefaultTenantAsync()
        {
            return await GetTenantByIdAsync(this.config.Value.TenantId);
        }

        /// <summary>
        /// Creates a new Tenant
        /// </summary>
        /// <param name="request">The request that contains the create parameters</param>
        /// <returns>The new tenant</returns>
        public async Task<Tenant> CreateTenantAsync(CreateTenantRequest request, CancellationToken cancellationToken = default)
        {
            var tenantClient = await clientBuilderService.GetTenantServiceClientAsync(cancellationToken);

            var createdTenant = await tenantClient.CreateTenantAsync(request, cancellationToken);

            logger.LogInformation("GTS: Created new tenant {tenant}", request.Tenant);

            return createdTenant;
        }

        /// <summary>
        /// Creates a new Tenant in the default project
        /// </summary>
        /// <param name="externalId">The ID you wish to use for the tenant</param>
        /// <returns>A new tenant</returns>
        public async Task<Tenant> CreateTenantAsync(string externalId, CancellationToken cancellationToken = default)
        {
            var request = new CreateTenantRequest()
            {
                ParentAsProjectName = new Google.Api.Gax.ResourceNames.ProjectName(this.config.Value.ProjectId),
                Tenant = new Tenant()
                {
                    ExternalId = externalId
                }
            };

            return await CreateTenantAsync(request, cancellationToken);
        }

        /// <summary>
        /// Delets a tenant in the default project
        /// </summary>
        /// <param name="tenantId">The tenant Id</param>
        public async Task DeleteTenantAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            var tenantClient = await clientBuilderService.GetTenantServiceClientAsync(cancellationToken);

            var request = new DeleteTenantRequest()
            {
                TenantName = TenantName.FromProjectTenant(this.config.Value.ProjectId, tenantId)
            };

            await tenantClient.DeleteTenantAsync(request, cancellationToken);
        }

    }
}
