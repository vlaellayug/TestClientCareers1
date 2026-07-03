using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using SixLabors.ImageSharp;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Imaging.ImageSharp.Media;

namespace Ph.StorageProviders.Cloudflare
{
    /// <summary>
    /// An <see cref="IImageUrlGenerator" /> implementation that transforms image URLs
    /// into Cloudflare-compatible URLs using their on-the-fly image optimization service.
    ///
    /// This generator reads Umbraco image processing options (such as crop, focal point,
    /// width, height, quality, format, etc.) and translates them into a Cloudflare image
    /// transformation URL with the `/cdn-cgi/image/` path.
    ///
    /// Cloudflare automatically optimizes and caches the image variants at the edge,
    /// improving performance without requiring local processing.
    ///
    /// See: https://developers.cloudflare.com/images/transform-images/transform-via-url/
    /// </summary>
    public class CloudflareImageUrlGenerator : IImageUrlGenerator
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="ImageSharpImageUrlGenerator" /> class.
        /// </summary>
        /// <param name="configuration">The ImageSharp configuration.</param>
        public CloudflareImageUrlGenerator(Configuration configuration)
            : this(configuration.ImageFormats.SelectMany(f => f.FileExtensions).ToArray())
        { }

        /// <summary>
        ///     Initializes a new instance of the <see cref="ImageSharpImageUrlGenerator" /> class.
        /// </summary>
        /// <param name="supportedImageFileTypes">The supported image file types/extensions.</param>
        /// <remarks>
        ///     This constructor is only used for testing.
        /// </remarks>
        internal CloudflareImageUrlGenerator(IEnumerable<string> supportedImageFileTypes) =>
            SupportedImageFileTypes = supportedImageFileTypes;
        
        public string? GetImageUrl(ImageUrlGenerationOptions options)
        {
            if (options?.ImageUrl == null)
            {
                return null;
            }
            
            var cfParams = new Dictionary<string, string?>();
            var furtherOptions = QueryHelpers.ParseQuery(options.FurtherOptions);

            // Crop
            if (options.Crop is { } crop)
            {
                cfParams["trim"] = FormattableString.Invariant($"{crop.Top};{crop.Right};{crop.Bottom};{crop.Left}");
            }

            // Focal point
            if (options.FocalPoint is { } focalPoint)
            {
                cfParams["gravity"] = FormattableString.Invariant($"{focalPoint.Left}x{focalPoint.Top}");               
            }

            // Crop mode → Cloudflare `fit`
            if (!string.IsNullOrWhiteSpace(options.ImageCropMode?.ToString()))
            {
                cfParams["fit"] = GetCloudflareFit(options.ImageCropMode.ToString()!);               
            }
            else if (furtherOptions.Remove("rmode", out StringValues mode))
            {
                cfParams["fit"] = GetCloudflareFit(mode[0]);                
            }
            else if (options.Crop != null || options.FocalPoint != null || (options.Width > 0 && options.Height > 0))
            {
                cfParams["fit"] = "cover";
            }

            // Width
            if (options.Width > 0)
            {
                cfParams["width"] = options.Width?.ToString(CultureInfo.InvariantCulture);               
            }

            // Height
            if (options.Height > 0)
            {
                cfParams["height"] = options.Height?.ToString(CultureInfo.InvariantCulture);              
            }

            // Format - we're supplying the crops to use so want to default to auto (may need to exclude some file types)
            //if (furtherOptions.Remove("format", out StringValues format))
            //{
            //    cfParams["format"] = format[0];                
            //}
            cfParams["format"] = "auto";

            // Quality
            if (options.Quality > 0)
            {
                cfParams["quality"] = options.Quality?.ToString(CultureInfo.InvariantCulture);                
            }
            else if (furtherOptions.Remove("quality", out StringValues quality))
            {
                cfParams["quality"] = quality[0];                
            }

            // Merge in any other leftover options
            foreach (var kvp in furtherOptions)
            {
                if (!cfParams.ContainsKey(kvp.Key))
                {
                    cfParams[kvp.Key] = kvp.Value.ToString();
                }
            }

            // No transformations needed? Return original
            if (cfParams.Count == 0)
                return options.ImageUrl;

            // Reconstruct transformed URL
            if (!Uri.TryCreate(options.ImageUrl, UriKind.Absolute, out var fullUri))
                return options.ImageUrl;

            var cfQueryString = string.Join(",", cfParams.Select(x => $"{x.Key}={x.Value}"));
            var transformedPath = $"/cdn-cgi/image/{cfQueryString}{fullUri.LocalPath}";

            var uriBuilder = new UriBuilder(fullUri)
            {
                Path = transformedPath,
                Query = string.Empty // Clear original query string
            };

            return uriBuilder.Uri.ToString();
        }

        private static string GetCloudflareFit(string? value)
        {
            return value?.ToLowerInvariant() switch
            {
                "crop" => "cover",
                "pad" => "contain",
                "max" => "scale-down",
                _ => value ?? "scale-down"
            };
        }

        public IEnumerable<string> SupportedImageFileTypes { get; }
    }
}
