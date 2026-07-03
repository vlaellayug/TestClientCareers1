using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Web;

namespace Ph.Ats.WorkdayDirect.Config
{
    /// <summary>
    /// Exposesw the Workday service endpoints, both bound (from config) and derived (computed once in Freeze).
    /// </summary>
    public sealed class WorkdayEndpoints
    {
        /// <summary>
        /// Gets the base URI for the Workday tenant, typically ending in "/ccx/".
        /// </summary>
        public required Uri ServiceBase { get; set; }

        /// <summary>
        /// Gets the workday tenant name, used in endpoint paths.
        /// </summary>
        public required string Tenant { get; set; }

        /// <summary>
        /// Gets the bound configuration for SOAP endpoints. Do not access directly, use the derived endpoints instead.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public required SoapConfig Soap { get; set; } = new();

        /// <summary>
        /// Gets the bound configuration for REST endpoints. Do not access directly, use the derived endpoints instead.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public required RestConfig Rest { get; set; } = new();

        /// <summary>
        /// Gets the bound configuration for RaaS endpoints. Do not access directly, use the derived endpoints instead.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public required RaaSConfig Raas { get; set; } = new();

        // Cached (computed once in Freeze)
        private bool _frozen;
        private Uri? _oauthTokenEndpoint, _soapBase, _recruiting, _hr, _integrations, _questionnaire, _jobPostingSupplementary;
        private ReadOnlyDictionary<string, string>? _restServicesRO;

        /// <summary>
        /// Precomputes and caches all derived endpoints. Idempotent.
        /// Assumes validation has already been performed by IValidateOptions.
        /// </summary>
        public void Freeze()
        {
            if (_frozen) return;

            // Debug-only guardrails (cheap, helpful in tests if Validate wasn't run)
            Debug.Assert(ServiceBase.ToString().EndsWith("/ccx/", StringComparison.OrdinalIgnoreCase),
                "Endpoints.ClusterBase should end with '/ccx/'. This should be enforced by IValidateOptions.");

            // Precompute derived URIs
            _oauthTokenEndpoint = Combine("oauth2", Tenant, "token");
            _soapBase = Combine("service", Tenant);
            _recruiting = Combine(_soapBase, Soap.RecruitingPath, Soap.RecruitingVersion);
            _hr = Combine(_soapBase, Soap.HumanResourcesPath, Soap.HumanResourcesVersion);
            _integrations = Combine(_soapBase, Soap.IntegrationsPath, Soap.IntegrationsVersion);

            if (Raas.QuestionnaireReport is not null)
            {
                var ub = new UriBuilder(Raas.QuestionnaireReport);
                var q = HttpUtility.ParseQueryString(ub.Query ?? string.Empty);
                q["format"] = Raas.Format ?? "xml";
                ub.Query = q.ToString()!;
                _questionnaire = ub.Uri;
            }

            if (Raas.JobPostingSupplementaryReport is not null)
            {
                var ub = new UriBuilder(Raas.JobPostingSupplementaryReport);
                var q = HttpUtility.ParseQueryString(ub.Query ?? string.Empty);
                q["format"] = Raas.Format ?? "xml";
                ub.Query = q.ToString()!;
                _jobPostingSupplementary = ub.Uri;
            }

            // Make REST services map read-only (defensive copy)
            _restServicesRO = new ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(Rest.Services, StringComparer.OrdinalIgnoreCase));

            _frozen = true;
        }

        // Public API returns cached values
        public Uri OAuthTokenEndpoint => Require(_oauthTokenEndpoint);

        public Uri SoapBase => Require(_soapBase);

        public Uri RecruitingEndpoint => Require(_recruiting);

        public Uri HumanResourcesEndpoint => Require(_hr);

        public Uri IntegrationsEndpoint => Require(_integrations);

        public Uri QuestionnaireReportEndpoint => _questionnaire ?? throw new InvalidOperationException("RaaS QuestionnaireReport not configured.");

        public Uri? JobPostingSupplementaryReportEndpoint => _jobPostingSupplementary;

        // Convenience
        public Uri? PersonApiBase => TryGetRestBase("person", out var u) ? u : null;

        public bool TryGetRestBase(string service, [NotNullWhen(returnValue: true)] out Uri? baseUri)
        {
            EnsureFrozen();
            if (_restServicesRO!.TryGetValue(service, out var v) && !string.IsNullOrWhiteSpace(v))
            {
                baseUri = RestBase(service, v);
                return true;
            }
            baseUri = null;
            return false;
        }

        public Uri RestBase(string service, string version)
        {
            EnsureFrozen();
            return Combine("api", service, $"v{version}", Tenant);
        }

        public Uri GetRestEndpoint(string service, string relativePath)
        {
            if (!TryGetRestBase(service, out var baseUri))
                throw new InvalidOperationException($"REST service '{service}' is not configured.");
            return new Uri(baseUri!, relativePath.TrimStart('/'));
        }

        // Helpers
        private static Uri Require(Uri? u) =>
            u ?? throw new InvalidOperationException("WorkdayEndpoints not frozen. Ensure Freeze() ran via IPostConfigureOptions.");

        private void EnsureFrozen()
        {
            if (!_frozen)
                throw new InvalidOperationException("WorkdayEndpoints not frozen. Ensure Freeze() ran via IPostConfigureOptions.");
        }

        private Uri Combine(params string[] segments) => Combine(ServiceBase, segments);

        private static Uri Combine(Uri root, params string[] segments)
        {
            var path = string.Join("/", segments.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim('/'))) + "/";
            return new Uri(root, path);
        }
    }
}
