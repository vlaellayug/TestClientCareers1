namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// SOAP service configuration. Not directly accessed, but used by <see cref="WorkdayEndpoints"/> to construct the full endpoint URIs.
    /// This class centralizes the configurable parts of Workday SOAP endpoint paths and versions,
    /// making it easier to manage and update these values without modifying the endpoint construction logic directly.
    /// </summary>
    public sealed class SoapConfig
    {
        /// <summary>
        /// Gets or sets the path segment for the Workday Recruiting service endpoint.
        /// This segment forms a crucial part of the full SOAP URI, typically following the base URL and tenant identifier,
        /// to direct requests to the correct Workday service module.
        /// </summary>
        /// <remarks>
        /// Defaults to "Recruiting" as per standard Workday API conventions.
        /// This value should match the expected path segment configured in the Workday tenant for the Recruiting service.
        /// </remarks>
        public string RecruitingPath { get; set; } = "Recruiting";

        /// <summary>
        /// Gets or sets the API version for the Workday Recruiting service.
        /// Specifying the version is critical for ensuring compatibility with the Workday tenant's API capabilities
        /// and for accessing specific features or data structures available in that version.
        /// </summary>
        /// <remarks>
        /// Defaults to "v45.0". This version should align with the Workday tenant's supported API versions
        /// to prevent compatibility issues or unexpected behavior.
        /// </remarks>
        public string RecruitingVersion { get; set; } = "v45.0";

        /// <summary>
        /// Gets or sets the path segment for the Workday Human Resources service endpoint.
        /// This segment is used to differentiate the HR service from other Workday services within the URI structure,
        /// ensuring requests are routed to the correct functional area.
        /// </summary>
        /// <remarks>
        /// Defaults to "Human_Resources" following Workday's standard endpoint naming conventions.
        /// </remarks>
        public string HumanResourcesPath { get; set; } = "Human_Resources";

        /// <summary>
        /// Gets or sets the API version for the Workday Human Resources service.
        /// The version dictates the available operations, data structures, and business logic for HR-related API calls,
        /// ensuring that the client application interacts correctly with the Workday system.
        /// </summary>
        /// <remarks>
        /// Defaults to "v45.0". Ensure this matches the Workday tenant's configured API version for HR
        /// to maintain stable and predictable API interactions.
        /// </remarks>
        public string HumanResourcesVersion { get; set; } = "v45.0";

        /// <summary>
        /// Gets or sets the path segment for the Workday Integrations service endpoint.
        /// This path is typically used for general integration-related services that are distinct
        /// from specific functional areas like Recruiting or HR, providing a dedicated endpoint for integration tasks.
        /// </summary>
        /// <remarks>
        /// Defaults to "Integrations" as per Workday's common endpoint structure.
        /// </remarks>
        public string IntegrationsPath { get; set; } = "Integrations";

        /// <summary>
        /// Gets or sets the API version for the Workday Integrations service.
        /// The version ensures that integration-specific API calls use the correct contract and functionality,
        /// which is vital for reliable data exchange and process automation.
        /// </summary>
        /// <remarks>
        /// Defaults to "v45.0". This version should be consistent with the Workday tenant's integration API support
        /// to avoid errors related to mismatched API contracts.
        /// </remarks>
        public string IntegrationsVersion { get; set; } = "v45.0";
    }
}
