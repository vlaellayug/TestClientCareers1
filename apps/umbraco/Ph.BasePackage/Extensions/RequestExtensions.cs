using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions to the HTTP request class
    /// </summary>
    public static class RequestExtensions
    {
        // headers to check for forwarded client IP address
        public static readonly string[] ForwardedIpAddressHeaders =
        [
            "X-Azure-ClientIP", "X-Forwarded-For", "CF-Connecting-IP"
        ];

        private static readonly string[] BotUAstrings =
        [
            "bot", "spider", "crawler", "slurp", "wget", "curl", "MSIE", "AppInsights", "facebook", "Let's Encrypt", "HeadlessChrome", "UptimeRobot", "Barkrowler", "Siteimprove", "heritrix", "Pingdom", "Google"
        ];

        private static readonly string[] BadBotUAstrings =
        [
            "PetalBot", "MJ12Bot", "RyteBot", "Aspiegel", "Ahrefs", "Semrush", "DotBot", "Turnitin",
            "detectify", "anthropic-ai", "DataForSeoBot", "python", "BarklisBot", "headlesschrome",
            "8LEGS", "feedonomics", "Amazon-Route53", "acme.zerossl", "Detectify", "axios",
            "SnapchatAds", "Wget", "SemrushBot", "blexbot", "siteimprove", "thinkers-bot",
            "rogerbot", "Assetnote", "emsi_bot", "NL-Crawler", "TrackIFBot", "Majestic", "cortex",
            "screaming frog", "workbaron", "Claude", "Mozilla/4.0"
        ];

        private static readonly string[] MaliciousBotUAstrings =
        [
            "bxss.me", "fuzz faster", "guzzlehttp", "restsharp", "fasthttp", "Wget", "node-fetch", "go-http-client", "curl", "http.rb", "Scrapy", "AntBot", "Mozilla;", "test-bot", "arctic wolf", "okhttp",
            "Mozilla#", "Assetnote", "NL-Crawler", "rest-client", "Bytespider", "fidget-spinner-bot", "gobuster", "DirBuster", "lua-resty", "ThousandEyes", "axios", "HTTrack", "Assetnote", "ruby",
            "phenom-cybersecurity", "MyCrawler", "Wget", "BugBountyBot", "my-tiny-bot", "d0xing", "userAgent",
            "print(", "select(0)", "<!--", "sleep(", "0\"XOR", "concat(", "nslookup", "gethostbyname", "-1 OR 2", "echo ", "@@1", "1=0+0+0+1", ")))))))", "!(()&&!|*|*|", "1'\"", "waitfor delay"
        ];

        private static readonly string[] AllowedBotUAStrings =
        [
            "OneTrustBot", "Cookiebot", "LogicMonitor SiteMonitor", "UptimeRobot"
        ];

        private static readonly string[] DodgyReferrers =
        [
            "https://www.google.com/search?hl=en&q=testing", "bxss.me", "1'\""
        ];

        /// <summary>
        /// The header name used to carry the culture via AJAX requests
        /// </summary>
        public const string XPhCultureHeader = "X-Ph-Culture";

        /// <summary>
        /// Determins if this request is a forwarded HTTPS request (such as via CloudFlare flexible SSL)
        /// </summary>
        /// <param name="request">The HTTP request to check</param>
        /// <returns>True if this is a forwarded secure request; otherwise false</returns>
        public static bool IsForwardedSecureRequest(this HttpRequest request)
        {
            if (request?.Headers is null)
            {
                return false;
            }

            foreach (var header in ForwardedIpAddressHeaders)
            {
                if (request.Headers.ContainsKey(header))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks if the Sec-Fetch-Site header is set to "same-origin"
        /// </summary>
        /// <param name="request">The request</param>
        /// <remarks>See https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Sec-Fetch-Site </remarks>
        public static bool HasSameOriginHeader(this HttpRequest request) => request.Headers.HasSameOriginHeader();

        public static bool HasSameOriginHeader(this IHeaderDictionary headers)
        {
            if (headers.TryGetValue("Sec-Fetch-Site", out var origin))
            {
                if (origin == "same-origin")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets the user agent string from the request headers
        /// </summary>
        public static string GetUserAgent(this HttpRequest request) => request.Headers.UserAgent.ToString() ?? string.Empty;

        /// <summary>
        /// Gets the referrer from the request headers
        /// </summary>
        public static string GetReferrer(this HttpRequest request) => request.Headers.Referer.ToString() ?? string.Empty;

        /// <summary>
        /// Gets the absolute base URL for the site from the current request
        /// </summary>
        public static string GetBaseUrl(this HttpRequest request) => Helpers.UriHelper.GetBaseUrlForSite(request);

        /// <summary>
        /// Gets the absolute base URI from the current request
        /// </summary>
        public static Uri GetBaseUri(this HttpRequest request) => new Uri(request.GetBaseUrl());

        /// <summary>
        /// Checks whether a request contains a specific cookie key (the value doesn't matter)
        /// </summary>
        /// <param name="request">The request</param>
        /// <param name="key">The cookie name to check</param>
        /// <returns>True if found; otherwise false</returns>
        public static bool ContainsCookie(this HttpRequest request, string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            return request.Cookies.ContainsKey(key);
        }

        /// <summary>
        /// Contains the shared logic for bot detection.
        /// </summary>
        private static bool IsProbablyABotLogic(string? userAgent, IHeaderDictionary headers, IRequestCookieCollection? cookies, int queryCount, bool checkCookies, bool checkQueryParams)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return true;
            }

            // Immediately allow known-good infra bots
            if (ContainsAny(userAgent, AllowedBotUAStrings))
            {
                return false;
            }

            // Heuristic checks
            if (!userAgent.StartsWith("Mozilla/5.0", StringComparison.Ordinal))
            {
                return true;
            }

            if (userAgent.Length < 50)
            {
                return true;
            }

            if (StringValues.IsNullOrEmpty(headers.Accept))
            {
                return true;
            }

            if (checkCookies && (cookies is null || cookies.Count == 0))
            {
                return true;
            }

            if (checkQueryParams && queryCount > 48)
            {
                return true;
            }

            // Check against the general bot blocklist.
            return ContainsAny(userAgent, BotUAstrings);
        }

        /// <summary>
        /// Rough check that catches most common legitimate bots.
        /// </summary>
        public static bool IsProbablyABot(this HttpRequest request, bool checkCookies = false, bool checkQueryParams = false)
        {
            return IsProbablyABotLogic(
                request.GetUserAgent(),
                request.Headers,
                request.Cookies,
                request.Query?.Count ?? 0,
                checkCookies,
                checkQueryParams);
        }

        /// <summary>
        /// Rough check that catches most common legitimate bots (limited to header checks).
        /// </summary>
        public static bool IsProbablyABot(this IHttpRequestFeature request)
        {
            return IsProbablyABotLogic(
                request.Headers.UserAgent,
                request.Headers,
                null,
                0,
                checkCookies: false,
                checkQueryParams: false);
        }

        /// <summary>
        /// Checks if this request is made by a bad bot (based on list of known UserAgents)
        /// </summary>
        public static bool IsABadBot(this HttpRequest request)
        {
            string userAgent = request.GetUserAgent();
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return true;
            }

            return ContainsAny(userAgent, BadBotUAstrings);
        }

        /// <summary>
        /// Gets whether the request contains a malicious referrer.
        /// </summary>
        public static bool ContainsDodgyReferrer(this HttpRequest request) =>
            ContainsAny(request.GetReferrer(), DodgyReferrers);

        /// <summary>
        /// Gets whether the request is (probably) malicious.
        /// </summary>
        public static bool IsMalicious(this HttpRequest request) =>
            request.IsAMaliciousBot() || request.ContainsDodgyReferrer();

        /// <summary>
        /// Checks if this request is made by a user agent known for making malicious requests.
        /// </summary>
        public static bool IsAMaliciousBot(this HttpRequest request) =>
            IsMaliciousUserAgent(request.GetUserAgent());

        /// <summary>
        /// Checks if this request is made by a user agent known for making malicious requests.
        /// </summary>
        public static bool IsAMaliciousBot(this IHttpRequestFeature request) =>
            IsMaliciousUserAgent(request.Headers.UserAgent);

        /// <summary>
        /// Gets whether the User Agent contains a potentially malicious string
        /// </summary>
        /// <summary>
        /// Gets whether the User Agent contains a potentially malicious string
        /// </summary>
        public static bool IsMaliciousUserAgent(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return true;
            }

            return ContainsAny(userAgent, MaliciousBotUAstrings);
        }

        /// <summary>
        /// Gets whether the request originated from Azure Front Door
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>True if the X-Azure-FDID header is present</returns>
        public static bool IsAzureFrontDoor(this HttpRequest request) => request.Headers.ContainsKey("X-Azure-FDID");

        /// <summary>
        /// Gets whether the request is localhost but not using Azure Front Door (so really local)
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>True if it is local and not on Front Door; otherwise false</returns>
        public static bool IsLocalNotFrontDoor(this HttpRequest request) => request.IsLocal() && !request.IsAzureFrontDoor();

        /// <summary>
        /// Gets the Azure Front Door identifier from the X-Azure-FDID header, if present
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>The ID string or empty string</returns>
        public static string GetAzureFrontDoorID(this HttpRequest request) => request.Headers.TryGetValue("X-Azure-FDID", out var id) ? id.ToString() : string.Empty;

        /// <summary>
        /// Gets the CloudFlare Ray ID from the Cf-Ray header, if present
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>The ID string or empty string</returns>
        /// <remarks>See https://developers.cloudflare.com/fundamentals/reference/http-headers/#cf-ray</remarks>
        public static string GetCloudFlareRayID(this HttpRequest request) => request.Headers.TryGetValue("Cf-Ray", out var id) ? id.ToString() : string.Empty;

        /// <summary>
        /// The CF-IPCountry header contains a two-character country code of the originating visitor's country.
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>The two character country code or an empty string if not present</returns>
        /// <remarks>See https://developers.cloudflare.com/fundamentals/reference/http-headers/#cf-ipcountry</remarks>
        public static string GetCloudFlareVisitorCountryCode(this HttpRequest request) => request.Headers.TryGetValue("CF-IPCountry", out var id) ? id.ToString() : string.Empty;

        /// <summary>
        /// The CloudFront-Viewer-Country header contains a two-character country code of the originating visitor's country.
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>The two character country code or an empty string if not present</returns>
        /// <remarks>See https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/adding-cloudfront-headers.html#cloudfront-headers-viewer-location</remarks>
        public static string GetCloudFrontVisitorCountryCode(this HttpRequest request) => request.Headers.TryGetValue("CloudFront-Viewer-Country", out var id) ? id.ToString() : string.Empty;

        /// <summary>
        /// Tries to get the culture if it has been manually set (in the <see cref="XPhCultureHeader"/> and if it's an Ajax request
        /// </summary>
        /// <param name="request">The current request</param>
        /// <param name="culture">The culture to attempt to get</param>
        /// <returns>True if a culture exists; otherwise false</returns>
        public static bool TryGetAjaxCulture(this HttpRequest request, [NotNullWhen(returnValue: true)] out string? culture)
        {
            culture = null;

            if (request.IsAjaxRequest())
            {
                culture = request.Headers[XPhCultureHeader];
            }

            return !string.IsNullOrEmpty(culture);
        }

        public static bool IsAjaxRequest(this HttpRequest request)
        {
            if (request.Headers.TryGetValue("X-Requested-With", out var requestedWith))
            {
                return requestedWith.ToString().InvariantEquals("XMLHttpRequest");
            }

            return false;
        }

        /// <summary>
        /// Sets the thread culture based on the value of the <see cref="XPhCultureHeader"/> header
        /// </summary>
        /// <param name="request">The current request</param>
        /// <remarks>
        /// This is a bit hacky, but AJAX requests don't contain the Umbraco culture, so has to be set manually
        /// </remarks>
        public static void SetThreadCulture(this HttpRequest request)
        {
            if (request.TryGetAjaxCulture(out var culture))
            {
                if (!string.IsNullOrEmpty(culture) && !Thread.CurrentThread.CurrentCulture.Name.InvariantEquals(culture))
                {
                    Thread.CurrentThread.CurrentCulture = new CultureInfo(culture.ToString());
                }
            }
        }

        /// <summary>
        /// Sets the "X-Requested-With" header to "XMLHttpRequest"
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <remarks>
        /// This enables it to work with the IsAjaxRequest() extension
        /// </remarks>
        public static void SetAsAjaxRequest(this HttpRequest request)
        {
            request.Headers.XRequestedWith = "XMLHttpRequest";
        }

        /// <summary>
        /// Sets the current request as an Ajax request and adds the culture to the <see cref="XPhCultureHeader"/> header
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <param name="culture">The culture code to set</param>
        public static void SetAjaxCulture(this HttpRequest request, string culture)
        {
            request.SetAsAjaxRequest();

            if (culture != null)
            {
                request.Headers[XPhCultureHeader] = culture;
            }
        }

        /// <summary>
        /// Gets the original Client ID, if forwarded by a proxy such as Front Door, otherwise returns the standard UserHostAddress value
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>An IP address string</returns>
        /// <remarks>See <see cref="ForwardedIpAddressHeaders"/> list</remarks>
        public static string GetOriginIpAddress(this HttpRequest request)
        {
            if (request.Headers != null)
            {
                foreach (var name in ForwardedIpAddressHeaders)
                {
                    if (request.Headers.TryGetValue(name, out var ip))
                    {
                        return ip.ToString();
                    }
                }
            }

            return request.HttpContext.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
        }

        /// <summary>
        /// Gets the front door request reference, if set
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <returns>The Front Door reference, or null if the header not present</returns>
        /// <remarks>
        /// See https://docs.microsoft.com/en-us/azure/frontdoor/front-door-http-headers-protocol
        /// </remarks>
        public static string GetFrontDoorRef(this HttpRequest request)
        {
            if (request.Headers != null)
            {
                if (request.Headers.TryGetValue("X-Azure-Ref", out var reference))
                {
                    return reference.ToString();
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Determins whether we can show profiling information
        /// </summary>
        /// <param name="request">The current HTTP request</param>
        /// <returns>True if we can show profile; otherwise false</returns>
        public static bool ShouldProfile(this HttpRequest request)
        {
            if (request.IsClientSideRequest())
            {
                return false;
            }

            if (bool.TryParse(request.Query["umbDebug"], out var umbDebug))
            {
                return umbDebug;
            }

            if (bool.TryParse(request.Cookies["UMB-DEBUG"], out var cUmbDebug))
            {
                return cUmbDebug;
            }

            if (bool.TryParse(request.Headers["X-UMB-DEBUG"], out var xUmbDebug))
            {
                return xUmbDebug;
            }

            return false;
        }

        /// <summary>
        /// Gets a "raw" cookie value directly from the request headers
        /// </summary>
        /// <param name="headers">The HTTP headers</param>
        /// <param name="name">The name of the cookie (case insensitive)</param>
        /// <param name="decode">Whether to URL decode the value or not - default is not</param>
        /// <returns>The cookie value or null if not found</returns>
        public static string? GetRawCookie(this IHeaderDictionary headers, string name, bool decode = false)
        {
            if (string.IsNullOrEmpty(name) || headers.Cookie.Count == 0)
            {
                return null;
            }

            // There can be multiple Cookie headers; iterate them all
            foreach (var header in headers.Cookie)
            {
                if (string.IsNullOrEmpty(header))
                {
                    continue;
                }

                // Cookie: a=b; c=d; e
                var segments = header.Split(';', StringSplitOptions.RemoveEmptyEntries);

                foreach (var segment in segments)
                {
                    var part = segment.AsSpan().Trim(); // trim whitespace around "name=value"
                    if (part.Length == 0) continue;

                    int equalsIndex = part.IndexOf('=');
                    ReadOnlySpan<char> nameSpan;
                    ReadOnlySpan<char> valueSpan;

                    if (equalsIndex < 0)
                    {
                        nameSpan = part;
                        valueSpan = ReadOnlySpan<char>.Empty;
                    }
                    else
                    {
                        nameSpan = part[..equalsIndex].Trim();
                        valueSpan = (equalsIndex + 1 < part.Length)
                            ? part[(equalsIndex + 1)..]
                            : ReadOnlySpan<char>.Empty;
                    }

                    if (nameSpan.Equals(name.AsSpan(), StringComparison.OrdinalIgnoreCase))
                    {
                        var valueString = valueSpan.ToString();
                        return decode ? HttpUtility.UrlDecode(valueString) : valueString;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Gets a "raw" cookie value directly from the request headers
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <param name="name">The name of the cookie (case insensitive)</param>
        /// <param name="decode">Whether to URL decode the value or not - default is not</param>
        /// <returns>The cookie value or null if not found</returns>
        public static string? GetRawCookie(this HttpRequest request, string name, bool decode = false)
        {
            return request.Headers.GetRawCookie(name, decode);
        }

        private static bool ContainsAny(string source, string[] needles)
        {
            if (string.IsNullOrEmpty(source)) return false;

            foreach (var n in needles)
            {
                if (source.Contains(n, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
