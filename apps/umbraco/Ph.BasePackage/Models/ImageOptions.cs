using Ph.BasePackage.Configuration;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Web.Processors;
using System.Text;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the options for the ImageSharp processor
    /// Call <see cref="ToString()"/> to generate the query string
    /// </summary>
    public sealed class ImageOptions
    {
        #region Privates

        private readonly Dictionary<string, string> opts = new();

        #endregion Privates

        /// <summary>
        /// Gets the current config
        /// </summary>
        public ImagingConfig Config { get; private set; }

        #region Constructors

        /// <summary>
        /// Create a new, empty instance of the image options using defaults in the config
        /// </summary>
        public ImageOptions(ImagingConfig config)
        {
            this.Config = config ?? new ImagingConfig();
            this.Mode = this.Config.DefaultResizeMode;
            this.Quality = this.Config.DefaultQuality;
        }

        /// <summary>
        /// Create a new instance of image options with passed in values
        /// </summary>
        /// <param name="config">The default config</param>
        /// <param name="width">The width in pixels</param>
        /// <param name="height">The height in pixels</param>
        /// <param name="mode">The mode used for resizing the image</param>
        /// <param name="quality">The quality level for compression (higher = better quality but larger file)</param>
        /// <param name="formatMode">The format for the output file - defaults to existing format if null</param>
        public ImageOptions(ImagingConfig config, int? width = null, int? height = null, ResizeMode? mode = null, int? quality = null, FormatMode? formatMode = null)
            : this(config)
        {
            this.Width = width;
            this.Height = height;
            this.Format = formatMode;
            this.Mode = mode ?? config.DefaultResizeMode;
            this.Quality = quality ?? config.DefaultQuality;
            this.BgColor = config.DefaultBgColor;
        }

        #endregion Constructors

        #region Public Properties

        /// <summary>
        /// Get or set the target width of the image
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Get or set the target height of the image
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Get or set the mode used to resize the image
        /// </summary>
        public ResizeMode? Mode { get; set; }

        /// <summary>
        /// Get or set the background colour for transparent images
        /// </summary>
        public string? BgColor { get; set; }

        /// <summary>
        /// Get or set the background colour when the image is padded
        /// </summary>
        public string? PadColor { get; set; }

        /// <summary>
        /// Gets the format to convert the image to
        /// </summary>
        public FormatMode? Format { get; set; }

        /// <summary>
        /// Gets the quality mode
        /// </summary>
        public int Quality { get; set; }

        /// <summary>
        /// Get or set whether to escape the ampersand character when calling ToString(). Default is no escaping.
        /// </summary>
        public bool EscapeAmpersand { get; set; }

        #endregion Public Properties

        /// <summary>
        /// Adds a custom key and value to the options
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void AddCustomValue(string key, object value)
        {
            var val = value.ToString();

            if (!string.IsNullOrEmpty(val))
            {
                AddParameter(key, val);
            }
        }

        /// <summary>
        /// Adds a custom key and value to the options
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void AddCustomValue(string key, string value)
        {
            AddParameter(key, value.ToString());
        }

        /// <summary>
        /// Outputs the options as a querystring
        /// </summary>
        /// <returns>A querystring with all the configured values in</returns>
        public override string ToString()
        {
            AddParameter(ResizeWebProcessor.Width, this.Width);
            AddParameter(ResizeWebProcessor.Height, this.Height);

            if (this.Format != FormatMode.Original)
            {
                AddParameter(BackgroundColorWebProcessor.Color, this.BgColor);
                AddParameter(ResizeWebProcessor.Color, this.PadColor);
                AddParameter(ResizeWebProcessor.Mode, this.Mode);
                AddParameter(FormatWebProcessor.Format, this.Format);
                AddParameter<int>(QualityWebProcessor.Quality, this.Quality);
            }

            var sb = new StringBuilder();
            bool first = true;

            foreach (var value in opts)
            {
                string separator = first ? string.Empty : (this.EscapeAmpersand ? "&amp;" : "&");
                sb.AppendFormat("{0}{1}={2}", separator, value.Key, value.Value);
                first = false;
            }

            return sb.ToString();
        }

        private void AddParameter<T>(string name, T? param) where T : struct
        {
            if (param.HasValue)
            {
                var val = param.Value.ToString();

                if (!string.IsNullOrEmpty(val))
                {
                    AddParameter(name, val.ToLowerInvariant());
                }
            }
        }

        private void AddParameter(string name, string? param)
        {
            if (!string.IsNullOrEmpty(param))
            {
                opts.TryAdd(name, param.ToString());
            }
        }
    }
}