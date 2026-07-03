using System.Diagnostics.CodeAnalysis;
using Ph.Ats.WorkdayDirect.Config;

namespace Ph.Ats.WorkdayDirect.Soap
{
    public static class ServiceTypeResolver
    {
        /// <summary>
        /// Attempts to resolve the XML template folder name for the given service type.
        /// </summary>
        public static bool TryGetFolderForService(ServiceType serviceType, [NotNullWhen(returnValue: true)] out string? folder)
        {
            switch (serviceType)
            {
                case ServiceType.Recruiting:
                    folder = "Recruiting";
                    return true;

                case ServiceType.HumanResources:
                    folder = "HR";
                    return true;

                case ServiceType.Integrations:
                    folder = "Integrations";
                    return true;

                default:
                    folder = null;
                    return false;
            }
        }

        /// <summary>
        /// Attempts to resolve the SOAP endpoint for the given service type.
        /// </summary>
        public static bool TryGetEndpointForService(ServiceType serviceType, WorkdayConfig config, [NotNullWhen(returnValue: true)] out Uri? endpoint)
        {
            // UPDATED: now uses config.Endpoints instead of config.Services
            switch (serviceType)
            {
                case ServiceType.Recruiting:
                    endpoint = config.Endpoints.RecruitingEndpoint;
                    return true;

                case ServiceType.HumanResources:
                    endpoint = config.Endpoints.HumanResourcesEndpoint;
                    return true;

                case ServiceType.Integrations:
                    endpoint = config.Endpoints.IntegrationsEndpoint;
                    return true;

                default:
                    endpoint = null;
                    return false;
            }
        }
    }
}