using Microsoft.Extensions.Options;

namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Used to validate and post-configure WorkdayConfig after it has been bound from configuration.
    /// </summary>
    public sealed class WorkdayConfigSetup : IValidateOptions<WorkdayConfig>, IPostConfigureOptions<WorkdayConfig>
    {
        public ValidateOptionsResult Validate(string? name, WorkdayConfig options)
        {
            var failures = new List<string>();

            // Validate Auth block
            if (options.Auth is null)
            {
                failures.Add("Auth configuration is required.");
            }
            else
            {
                if (string.IsNullOrWhiteSpace(options.Auth.ClientId))
                    failures.Add("Auth.ClientId is required.");
                if (string.IsNullOrWhiteSpace(options.Auth.ClientSecret))
                    failures.Add("Auth.ClientSecret is required.");
            }

            // Validate Refresh Tokens
            if (options.RefreshTokens is null || options.RefreshTokens.Count == 0)
            {
                failures.Add("At least one RefreshToken is required.");
            }
            else if (!options.RefreshTokens.ContainsKey(options.DefaultLanguageCode))
            {
                failures.Add($"RefreshTokens must contain an entry for the DefaultLanguageCode '{options.DefaultLanguageCode}'.");
            }

            if (string.IsNullOrWhiteSpace(options.JobPostingSiteId))
            {
                failures.Add("Workday JobPostingSiteId is required.");
            }

            if (options.Resilience.MaxConcurrentRequests < 1)
            {
                failures.Add("Resilience.MaxConcurrentRequests must be greater than zero.");
            }

            if (options.Resilience.RetryCount < 0)
            {
                failures.Add("Resilience.RetryCount cannot be negative.");
            }

            if (options.Resilience.BaseRetryDelayMs < 1)
            {
                failures.Add("Resilience.BaseRetryDelayMs must be greater than zero.");
            }

            if (options.Resilience.MaxRetryDelayMs < options.Resilience.BaseRetryDelayMs)
            {
                failures.Add("Resilience.MaxRetryDelayMs must be greater than or equal to Resilience.BaseRetryDelayMs.");
            }

            if (options.Endpoints is null)
            {
                failures.Add("Endpoints is required.");
                return ValidateOptionsResult.Fail(failures); // Early exit if endpoints missing
            }

            var ep = options.Endpoints;

            // Cluster & tenant
            if (ep.ServiceBase is null)
                failures.Add("Endpoints.ClusterBase is required.");
            else if (!ep.ServiceBase.ToString().EndsWith("/ccx/", StringComparison.OrdinalIgnoreCase))
                failures.Add("Endpoints.ClusterBase must end with '/ccx/'.");

            if (string.IsNullOrWhiteSpace(ep.Tenant))
                failures.Add("Endpoints.Tenant is required.");

            // SOAP
            void CheckSoap(string path, string ver, string name)
            {
                if (string.IsNullOrWhiteSpace(path))
                    failures.Add($"Endpoints.Soap.{name}Path is required.");
                if (string.IsNullOrWhiteSpace(ver))
                    failures.Add($"Endpoints.Soap.{name}Version is required.");
            }
            CheckSoap(ep.Soap.RecruitingPath, ep.Soap.RecruitingVersion, "Recruiting");
            CheckSoap(ep.Soap.HumanResourcesPath, ep.Soap.HumanResourcesVersion, "HumanResources");
            CheckSoap(ep.Soap.IntegrationsPath, ep.Soap.IntegrationsVersion, "Integrations");

            // REST services map (light checks; versions can be non-numeric if Workday changes format)
            if (ep.Rest?.Services is null)
            {
                failures.Add("Endpoints.Rest.Services is required (can be empty).");
            }
            else
            {
                foreach (var (svc, ver) in ep.Rest.Services)
                {
                    if (string.IsNullOrWhiteSpace(svc) || string.IsNullOrWhiteSpace(ver))
                        failures.Add($"Endpoints.Rest.Services entry invalid: '{svc}' => '{ver}'.");
                }
            }

            // RaaS (optional)
            if (ep.Raas is not null && ep.Raas.QuestionnaireReport is not null && !ep.Raas.QuestionnaireReport.IsAbsoluteUri)
                failures.Add("Endpoints.Raas.QuestionnaireReport must be an absolute URI if set.");

            return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures);
        }

        // Called after binding (and independently of Validate). We call Freeze here.
        public void PostConfigure(string? name, WorkdayConfig options)
        {
            options.LookupFilters.ExclusionsByReferenceType = new Dictionary<string, WorkdayLookupExclusionRule>(
                options.LookupFilters.ExclusionsByReferenceType ?? [],
                StringComparer.OrdinalIgnoreCase);

            // Freeze() precomputes and caches all derived endpoints; throws if misconfigured.
            options.Endpoints.Freeze();
        }
    }
}
