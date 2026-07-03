using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Auth.Internal
{
    /// <summary>
    /// Keeps externally handled SSO callback paths out of Umbraco content routing.
    /// </summary>
    internal sealed class SsoCallbackReservedPathsConfigurator : IConfigureOptions<GlobalSettings>
    {
        private readonly string callbackPath;

        public SsoCallbackReservedPathsConfigurator(string callbackPath)
        {
            this.callbackPath = callbackPath;
        }

        public void Configure(GlobalSettings options)
        {
            var reservedPath = ToReservedPath(callbackPath);
            if (string.IsNullOrWhiteSpace(reservedPath))
            {
                return;
            }

            var reservedPaths = SplitReservedPaths(options.ReservedPaths);
            if (reservedPaths.Any(path => string.Equals(path, reservedPath, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            reservedPaths.Add(reservedPath);
            options.ReservedPaths = string.Join(",", reservedPaths) + ",";
        }

        private static string ToReservedPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            var normalized = path.Trim();
            if (normalized.StartsWith("~/", StringComparison.Ordinal))
            {
                return normalized;
            }

            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = "/" + normalized;
            }

            return "~" + normalized;
        }

        private static List<string> SplitReservedPaths(string? reservedPaths)
        {
            if (string.IsNullOrWhiteSpace(reservedPaths))
            {
                return [];
            }

            return reservedPaths
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }
    }
}
