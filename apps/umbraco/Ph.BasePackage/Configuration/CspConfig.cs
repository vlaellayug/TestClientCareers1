namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Configuration for the Content Security Policy
    /// </summary>
    /// <remarks>
    /// See https://developer.mozilla.org/en-US/docs/Web/HTTP/CSP
    /// and https://cheatsheetseries.owasp.org/cheatsheets/Content_Security_Policy_Cheat_Sheet.html
    /// Our internal docs are: https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/93454431/Content+Security+Policy+CSP
    /// </remarks>
    public sealed class CspConfig
    {
        public const string ConfigSectionName = "CSP";
        public const string NonceScriptIdentifier = "NonceScript";

        /// <summary>
        /// Gets or sets the frontend CSP configuration
        /// </summary>
        public CspSettings Frontend { get; set; } = new();

        /// <summary>
        /// Gets or sets the backoffice CSP configuration
        /// </summary>
        public CspBackOfficeSettings BackOffice { get; set; } = new();
    }

    /// <summary>
    /// Shared CSP settings applicable to both Frontend and Backoffice.
    /// </summary>
    public abstract class CspSettingsBase
    {
        /// <summary>
        /// Gets whether the CSP is enabled and added as a header
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets whether the CSP just reports violations but doesn't block (useful for dev and debugging)
        /// </summary>
        public bool ReportOnly { get; set; }

        /// <summary>
        /// Serves as a fallback for the other fetch directives.
        /// </summary>
        public string? DefaultSrc { get; set; }

        /// <summary>
        /// Specifies valid sources for JavaScript and WebAssembly resources.
        /// </summary>
        public string? ScriptSrc { get; set; }

        /// <summary>
        /// Gets the source for style sheets
        /// </summary>
        public string? StyleSrc { get; set; }

        /// <summary>
        /// Specifies valid sources of images and favicons.
        /// </summary>
        public string? ImgSrc { get; set; }

        /// <summary>
        /// Restricts the URLs which can be loaded using script interfaces.
        /// </summary>
        public string? ConnectSrc { get; set; }

        /// <summary>
        /// Specifies valid sources for fonts loaded using @font-face
        /// </summary>
        public string? FontSrc { get; set; }

        /// <summary>
        /// Specifies valid sources for nested browsing contexts loaded into elements such as <frame> and <iframe>.
        /// </summary>
        public string? FrameSrc { get; set; }

        /// <summary>
        /// Specifies valid parents that may embed a page using <frame>, <iframe>, <object>, or <embed>.
        /// </summary>
        public virtual string? FrameAncestors { get; set; }

        /// <summary>
        /// Restricts the URLs which can be used in a document's <base> element.
        /// </summary>
        public string? BaseUri { get; set; }
    }

    /// <summary>
    /// CSP settings for frontend pages
    /// </summary>
    public sealed class CspSettings : CspSettingsBase
    {
        public CspSettings()
        {
            DefaultSrc = "'self'";
        }

        /// <summary>
        /// Whether to add a cryptographically generated nonce to the header.
        /// Note: This requires every script to have it, so isn't usually practical if clients are adding their own scripts via CMS
        /// </summary>
        public bool UseNonce { get; set; }

        /// <summary>
        /// Gets whether to add the "upgrade insecure requests" attribute
        /// </summary>
        public bool UpgradeInsecureRequests { get; set; } = true;

        /// <summary>
        /// Gets whether to allow unsafe evaluation to be added
        /// </summary>
        public bool UnsafeEval { get; set; } = true;

        /// <summary>
        /// Specifies valid sources for JavaScript <script> elements.
        /// </summary>
        public string? ScriptSrcElem { get; set; }

        /// <summary>
        /// Specifies valid sources for JavaScript inline event handlers.
        /// </summary>
        public string? ScriptSrcAttr { get; set; }

        /// <summary>
        /// Specifies valid sources for stylesheets <style> elements and <link> elements with rel="stylesheet".
        /// </summary>
        public string? StyleSrcElem { get; set; }

        /// <summary>
        /// Specifies valid sources for inline styles applied to individual DOM elements.
        /// </summary>
        public string? StyleSrcAttr { get; set; }

        /// <summary>
        /// Specifies valid sources for Worker, SharedWorker, or ServiceWorker scripts.
        /// </summary>
        public string? WorkerSrc { get; set; }

        /// <summary>
        /// Specifies valid sources for the <object> and <embed> elements.
        /// It is recommended to restrict this fetch-directive (e.g., explicitly set object-src 'none' if possible).
        /// </summary>
        public string? ObjectSrc { get; set; }

        /// <summary>
        /// Specifies valid sources for loading media using the <audio> , <video> and <track> elements.
        /// </summary>
        public string? MediaSrc { get; set; }

        /// <summary>
        /// Enables a sandbox for the requested resource similar to the <iframe> sandbox attribute.
        /// </summary>
        public string? Sandbox { get; set; }

        /// <summary>
        /// Defines the valid sources for web workers and nested browsing contexts loaded using elements such as <frame> and <iframe>.
        /// </summary>
        public string? ChildSrc { get; set; }

        /// <summary>
        /// Restricts the URLs which can be used as the target of a form submissions from a given context.
        /// </summary>
        public string? FormAction { get; set; }
    }

    /// <summary>
    /// CSP settings for backoffice pages
    /// </summary>
    /// <remarks>
    /// No specific properties for BackOffice at the moment - it inherits all standard directives from <see cref="CspSettingsBase"/>
    /// </remarks>
    public sealed class CspBackOfficeSettings : CspSettingsBase
    {
        public override string? FrameAncestors { get; set; } = "'self' https://my.happydance.website";
    }
}