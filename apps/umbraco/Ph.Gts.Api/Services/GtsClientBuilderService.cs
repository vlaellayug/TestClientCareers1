using Google.Apis.Auth.OAuth2;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Extensions;
using Newtonsoft.Json; // Added for JsonException as GTS uses Newtonsoft

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Singleton used for creating instances of the various RPC clients used to make requests
    /// We want these to be created just once and then are long-lived and reused for subsequent requests
    /// </summary>
    public sealed class GtsClientBuilderService
    {
        private readonly ILogger<GtsClientBuilderService> logger;
        private readonly IOptions<GtsConfig> gtsConfig;
        private readonly IWebHostEnvironment webHostEnvironment;

        // Private fields for cached clients
        private JobServiceClient? jobServiceClient;
        private EventServiceClient? eventServiceClient;
        private CompanyServiceClient? companyServiceClient;
        private TenantServiceClient? tenantServiceClient;

        // Private field to cache the loaded credential
        private GoogleCredential? googleCredential;

        public GtsClientBuilderService(ILogger<GtsClientBuilderService> logger, IOptions<GtsConfig> gtsConfig, IWebHostEnvironment webHostEnvironment)
        {
            this.logger = logger;
            this.gtsConfig = gtsConfig;
            this.webHostEnvironment = webHostEnvironment;
        }

        /// <summary>
        /// Gets the path to the JSON file, as defined in config
        /// </summary>
        /// <returns></returns>
        private string GetCredentialsPath() => webHostEnvironment.MapPathContentRoot(gtsConfig.Value.CredentialsPath);

        /// <summary>
        /// Gets an instance of the job service client used to query and create Jobs
        /// </summary>
        public async Task<JobServiceClient> GetJobServiceClientAsync(CancellationToken cancellationToken = default)
        {
            if (this.jobServiceClient == null)
            {
                logger.LogInformation("Creating a new GTS Job service client in {project}...", gtsConfig.Value.ProjectId);

                var credential = await GetOrCreateCredentialAsync(cancellationToken);

                var builder = new JobServiceClientBuilder()
                {
                    Credential = credential,
                    Logger = logger
                };

                this.jobServiceClient = await builder.BuildAsync(cancellationToken);
            }

            return jobServiceClient;
        }

        /// <summary>
        /// Gets an instance of the event service client used to raise Events
        /// </summary>
        public async Task<EventServiceClient> GetEventServiceClientAsync(CancellationToken cancellationToken = default)
        {
            if (this.eventServiceClient == null)
            {
                logger.LogInformation("Creating a new GTS Event service client in {project}...", gtsConfig.Value.ProjectId);

                var credential = await GetOrCreateCredentialAsync(cancellationToken);

                var build = new EventServiceClientBuilder()
                {
                    Credential = credential,
                    Logger = logger
                };

                this.eventServiceClient = await build.BuildAsync(cancellationToken);
            }

            return eventServiceClient;
        }

        /// <summary>
        /// Gets an instance of the company service client used to query and create Companies
        /// </summary>
        public async Task<CompanyServiceClient> GetCompanyServiceClientAsync(CancellationToken cancellationToken = default)
        {
            if (this.companyServiceClient == null)
            {
                logger.LogInformation("Creating a new GTS Company service client in {project}...", gtsConfig.Value.ProjectId);

                var credential = await GetOrCreateCredentialAsync(cancellationToken);

                var build = new CompanyServiceClientBuilder()
                {
                    Credential = credential,
                    Logger = logger
                };

                this.companyServiceClient = await build.BuildAsync(cancellationToken);
            }

            return companyServiceClient;
        }

        /// <summary>
        /// Gets an instance of the tenant service client used to query Tenants
        /// </summary>
        public async Task<TenantServiceClient> GetTenantServiceClientAsync(CancellationToken cancellationToken = default)
        {
            if (this.tenantServiceClient == null)
            {
                logger.LogInformation("Creating a new GTS Tenant service client in {project}...", gtsConfig.Value.ProjectId);

                var credential = await GetOrCreateCredentialAsync(cancellationToken);

                var build = new TenantServiceClientBuilder()
                {
                    Credential = credential,
                    Logger = logger
                };

                this.tenantServiceClient = await build.BuildAsync(cancellationToken);
            }

            return tenantServiceClient;
        }

        /// <summary>
        /// Securely loads the GoogleCredential from the JSON file *once* and caches it.
        /// </summary>
        private async Task<GoogleCredential> GetOrCreateCredentialAsync(CancellationToken cancellationToken = default)
        {
            // Only load the credential if it hasn't been loaded yet.
            if (this.googleCredential == null)
            {
                logger.LogInformation("Loading Google credentials from file...");

                string credentialsPath = GetCredentialsPath();
                string credentialsJson;

                try
                {
                    // Verify file exists
                    if (!File.Exists(credentialsPath))
                    {
                        logger.LogCritical("Google credentials file not found at path: {path}", credentialsPath);
                        throw new FileNotFoundException("Google credentials file not found.", credentialsPath);
                    }

                    // Read the file's content into a string asynchronously
                    credentialsJson = await File.ReadAllTextAsync(credentialsPath, cancellationToken);

                    if (string.IsNullOrWhiteSpace(credentialsJson))
                    {
                        logger.LogCritical("Google credentials file is empty or contains only whitespace. Path: {path}", credentialsPath);
                        throw new InvalidDataException("Google credentials file is empty.");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogCritical(ex, "Failed to read Google credentials file at path: {path}", credentialsPath);
                    // Re-throw to stop execution, as credentials are required
                    throw;
                }

                try
                {
                    // Use CredentialFactory, specifying the *type* of credential
                    var specificCredential = CredentialFactory.FromJson<ServiceAccountCredential>(credentialsJson);

                    // Convert and cache the general GoogleCredential
                    this.googleCredential = specificCredential.ToGoogleCredential();

                    logger.LogInformation("Successfully loaded and cached Google credentials.");
                }
                catch (JsonException jsonEx)
                {
                    logger.LogCritical(jsonEx, "Failed to parse Google credentials JSON. Check the file format. Path: {path}", credentialsPath);
                    // Re-throw as this is a critical failure
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogCritical(ex, "An unexpected error occurred while creating Google credential from JSON. Path: {path}", credentialsPath);
                    // Re-throw
                    throw;
                }
            }

            // If we're here, googleCredential should be set.
            return this.googleCredential!;
        }
    }
}