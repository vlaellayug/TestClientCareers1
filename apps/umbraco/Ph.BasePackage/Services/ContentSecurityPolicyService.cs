using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to generate a Content Secruity Policy body based on the <see cref="CspConfig"/> that is usually set in appSettings
    /// </summary>
    public sealed class ContentSecurityPolicyService : IContentSecurityPolicyService
    {
        private readonly IOptions<CspConfig> cspConfig;
        private readonly IOptions<AnalyticsConfig> analyticsConfig;
        private readonly IWebHostEnvironment webHostEnvironment;
        private CspResponse? cspResponse = null;
        private CspResponse? backOfficeCspResponse = null;

        public ContentSecurityPolicyService(IOptions<CspConfig> config, IOptions<AnalyticsConfig> analyticsConfig, IWebHostEnvironment webHostEnvironment)
        {
            this.cspConfig = config;
            this.analyticsConfig = analyticsConfig;
            this.webHostEnvironment = webHostEnvironment;
        }

        /// <summary>
        /// Gets a content security policy response. This is generated once and cached (unless a nonce is required) for all subsequent requests until the app is restarted.
        /// </summary>
        /// <param name="nonce">An optional nonce added to the header</param>
        /// <param name="config">Optional config - if not provided defaults to the injected config</param>
        /// <returns>A response containing the policy, header etc.</returns>
        public CspResponse GetContentSecurityPolicy(string? nonce, CspConfig? config = null)
        {
            if (cspResponse == null || nonce != null)
            {
                config ??= this.cspConfig.Value;

                CspResponse response = new()
                {
                    Enabled = config.Frontend.Enabled,
                    ReportOnly = config.Frontend.ReportOnly,
                    Nonce = nonce
                };

                var csp = new StringBuilder();

                AddSource(csp, "default-src", config.Frontend.DefaultSrc);
                AddNonceSource(csp, "script-src", nonce, config.Frontend.ScriptSrc);
                AddNonceSource(csp, "script-src-attr", nonce, config.Frontend.ScriptSrcAttr);
                AddNonceSource(csp, "script-src-elem", nonce, config.Frontend.ScriptSrcElem);
                AddSource(csp, "connect-src", config.Frontend.ConnectSrc);
                AddSource(csp, "img-src", config.Frontend.ImgSrc + (webHostEnvironment.IsDevelopment() ? " *.phusetechnology.dev *.happydance.dev" : string.Empty));
                AddSource(csp, "media-src", config.Frontend.MediaSrc);
                AddSource(csp, "frame-src", config.Frontend.FrameSrc);
                AddSource(csp, "object-src", config.Frontend.ObjectSrc);
                AddSource(csp, "font-src", config.Frontend.FontSrc);
                AddSource(csp, "style-src", config.Frontend.StyleSrc);
                AddSource(csp, "style-src-attr", config.Frontend.StyleSrcAttr);
                AddSource(csp, "style-src-elem", config.Frontend.StyleSrcElem);
                AddSource(csp, "child-src", config.Frontend.ChildSrc);
                AddSource(csp, "worker-src", config.Frontend.WorkerSrc);
                AddSource(csp, "form-action", config.Frontend.FormAction);
                AddSource(csp, "base-uri", config.Frontend.BaseUri);
                AddSource(csp, "frame-ancestors", config.Frontend.FrameAncestors);
                AddSource(csp, "sandbox", config.Frontend.Sandbox);

                if (config.Frontend.UpgradeInsecureRequests)
                {
                    csp.Append(" upgrade-insecure-requests;");
                }

                response.Policy = csp.ToString();

                cspResponse = response;
            }

            return cspResponse;
        }

        /// <summary>
        /// Gets a content security policy response for backoffice pages. This is generated once and cached for all subsequent requests until the app is restarted.
        /// </summary>
        /// <returns>A response containing the policy, header etc.</returns>
        public CspResponse GetBackOfficeContentSecurityPolicy()
        {
            if (backOfficeCspResponse == null)
            {
                var config = this.cspConfig.Value.BackOffice;

                CspResponse response = new()
                {
                    Enabled = config.Enabled,
                    ReportOnly = config.ReportOnly,
                    Nonce = null
                }
            ;

                var csp = new StringBuilder();

                AddSource(csp, "default-src", config.DefaultSrc);
                AddSource(csp, "script-src", config.ScriptSrc);
                AddSource(csp, "style-src", config.StyleSrc);
                AddSource(csp, "img-src", config.ImgSrc);
                AddSource(csp, "connect-src", config.ConnectSrc);
                AddSource(csp, "font-src", config.FontSrc);

                // Add frame-src with analytics report URL if both are configured
                var frameSrc = config.FrameSrc;
                if (!string.IsNullOrEmpty(frameSrc) && this.analyticsConfig.Value.HasReport)
                {
                    frameSrc = $"{frameSrc} {this.analyticsConfig.Value.ReportUrl}";
                }
                AddSource(csp, "frame-src", frameSrc);

                AddSource(csp, "frame-ancestors", config.FrameAncestors);
                AddSource(csp, "base-uri", config.BaseUri);

                response.Policy = csp.ToString();

                backOfficeCspResponse = response;
            }

            return backOfficeCspResponse;
        }

        private static void AddSource(StringBuilder csp, string name, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                csp.AppendFormat("{0} {1}; ", name, value);
            }
        }

        private static void AddNonceSource(StringBuilder csp, string source, string? nonce, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                if (!string.IsNullOrEmpty(nonce))
                {
                    csp.AppendFormat("{0} 'nonce-{1}'", source, nonce);
                }
                else
                {
                    csp.Append(source);
                }

                csp.AppendFormat(" {0}; ", value);
            }
        }
    }
}
