using Microsoft.Extensions.Options;
using Ph.Video.Models;
using Ph.Video.Parsers;
using System.Reflection;

namespace Ph.Video.Services
{
    /// <summary>
    /// Service for parsing embeddable parsers
    /// </summary>
    public sealed class VideoParserService : IVideoParserService
    {
        private static readonly Lazy<List<Type>> parsers = new(() => GetParsers());
        private readonly IOptions<VideoConfig> config;

        public VideoParserService(IOptions<VideoConfig> config)
        {
            this.config = config;
        }

        /// <summary>
        /// Gets the details such as video ID and embed URL from a given video URL. Can return null.
        /// </summary>
        /// <param name="url">The watch URL</param>
        /// <returns>The video details or null if none found</returns>
        public VideoResult? GetVideoDetails(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return null;
            }

            var lowerUrl = url.ToLowerInvariant();

            foreach (var handler in parsers.Value)
            {
                if (Activator.CreateInstance(handler) is IVideoParser handlerInstance && handlerInstance.IsParserFor(lowerUrl))
                {
                    return handlerInstance.GetVideoFrom(url.Trim(), config.Value.PrivacyMode);
                }
            }

            return null;
        }

        private static List<Type> GetParsers()
        {
            return Assembly.GetExecutingAssembly().ExportedTypes
            .Where(p => typeof(IVideoParser).IsAssignableFrom(p) && p.IsClass)
            .OrderBy(p => p.GetCustomAttributes().OfType<OrderByAttribute>()?.FirstOrDefault()?.Order ?? 100).ToList();
        }
    }
}
