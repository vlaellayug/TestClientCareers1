using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Services
{
    public interface IContentSecurityPolicyService
    {
        /// <summary>
        /// Gets a content security policy response for frontend pages
        /// </summary>
        /// <param name="nonce">An optional nonce added to the header</param>
        /// <param name="config">Optional config - if not provided defaults to the injected config</param>
        /// <returns>A response containing the policy, header etc.</returns>
        CspResponse GetContentSecurityPolicy(string? nonce = null, CspConfig? config = null);

        /// <summary>
        /// Gets a content security policy response for backoffice pages
        /// </summary>
        /// <returns>A response containing the policy, header etc.</returns>
        CspResponse GetBackOfficeContentSecurityPolicy();
    }
}