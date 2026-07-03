using Google.Api.Gax.ResourceNames;
using Google.Cloud.Talent.V4;

namespace Ph.Gts.Api
{
    /// <summary>
    /// Config for Google Talent Solutions
    /// </summary>
    public sealed class GtsConfig
    {
        /// <summary>
        /// Get the name of the configuration section
        /// </summary>
        public const string ConfigSectionName = "GTS";

        /// <summary>
        /// Gets the name of the session key that stores the last search reponse request identifier
        /// </summary>
        public const string RequestIdSessionKey = "Ph.GTS.RequestID";

        private const string defaultId = "xxx"; // if no ID set we use this as placeholder

        private string defaultCompanyId = defaultId;
        private string tenantId = defaultId;

        /// <summary>
        /// Gets the GTS project Id
        /// </summary>
        public string ProjectId { get; set; } = string.Empty;

        /// <summary>
        /// Gets the project name path (derived from the <see cref="ProjectId"/>)
        /// </summary>
        public ProjectName ProjectName => ProjectName.FromProject(this.ProjectId);

        /// <summary>
        /// Gets the GTS tenant Id being used
        /// </summary>
        public string TenantId { get => string.IsNullOrEmpty(tenantId) ? defaultId : tenantId; set => tenantId = value; }

        /// <summary>
        /// Gets the tenant name derived from the <see cref="ProjectId"/> and <see cref="TenantId"/>
        /// </summary>
        public TenantName TenantName => TenantName.FromProjectTenant(this.ProjectId, this.TenantId);

        /// <summary>
        /// Gets the default company Id to use (if non specified)
        /// </summary>
        public string DefaultCompanyId { get => string.IsNullOrEmpty(defaultCompanyId) ? defaultId : defaultCompanyId; set => defaultCompanyId = value; }

        /// <summary>
        /// Gets the default company name from the <see cref="ProjectId"/>, <see cref="TenantId"/> and <see cref="DefaultCompanyId"/>
        /// </summary>
        public CompanyName DefaultCompanyName => CompanyName.FromProjectTenantCompany(this.ProjectId, this.TenantId, this.DefaultCompanyId);

        /// <summary>
        /// Gets the relative path to where the credentials JSON is stored
        /// </summary>
        public string CredentialsPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets the maximum number of items that can be uploaded in a batch
        /// </summary>
        public int MaxUploadBatchSize => 200;
    }
}
