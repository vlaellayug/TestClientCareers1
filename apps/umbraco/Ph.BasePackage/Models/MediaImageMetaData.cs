using Ph.BasePackage.Helpers;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Gets the metadata about an Umbraco image
    /// </summary>
    public sealed class MediaImageMetaData
    {
        private ImageFormatType? _imageFormat = null;

        /// <summary>
        /// Instantiate the image metadata from image published content
        /// </summary>
        /// <param name="content">The image published content</param>
        public MediaImageMetaData(IPublishedContent content)
        {
            ArgumentNullException.ThrowIfNull(content);

            if (content.ItemType != PublishedItemType.Media)
            {
                throw new ArgumentOutOfRangeException(string.Format("The content ItemType must be of type 'Media' but you supplied the type '{0}'.", content.ItemType));
            }

            this.Content = content;
        }

        /// <summary>
        /// Get the underlying content
        /// </summary>
        public IPublishedContent Content { get; private set; }

        /// <summary>
        /// Get the image name
        /// </summary>
        public string Name => this.Content?.Name ?? string.Empty;

        /// <summary>
        /// Get the image width in pixels
        /// </summary>
        public int Width => this.Content.Value<int>(Constants.Conventions.Media.Width);

        /// <summary>
        /// Get the image height in pixels
        /// </summary>
        public int Height => this.Content.Value<int>(Constants.Conventions.Media.Height);

        /// <summary>
        /// Get the image size in bytes
        /// </summary>
        public int SizeInBytes => this.Content.Value<int>(Constants.Conventions.Media.Bytes);

        /// <summary>
        /// Get the image size in nicely formatted "human-readable" format
        /// </summary>
        public string SizeHumanReadable => FileHelper.GetHumanReadableFileSize(this.SizeInBytes);

        /// <summary>
        /// Get the file extension (without the leading dot)
        /// </summary>
        public string Extension => this.Content?.Value<string>(Constants.Conventions.Media.Extension) ?? string.Empty;

        /// <summary>
        /// Get the image format type (if it can be derived from the extension)
        /// </summary>
        public ImageFormatType ImageFormat
        {
            get
            {
                if (_imageFormat == null)
                {
                    switch (this.Extension)
                    {
                        case "jpg":
                        case "jpeg":
                            _imageFormat = ImageFormatType.Jpeg;
                            break;

                        case "png":
                            _imageFormat = ImageFormatType.Png;
                            break;

                        case "gif":
                            _imageFormat = ImageFormatType.Gif;
                            break;

                        case "svg":
                            _imageFormat = ImageFormatType.Svg;
                            break;

                        case "webp":
                            _imageFormat = ImageFormatType.Webp;
                            break;

                        default:
                            _imageFormat = ImageFormatType.Unknown;
                            break;
                    }
                }

                return _imageFormat.Value;
            }
        }

        /// <summary>
        /// Get a human readable string containg the main metadata info
        /// </summary>
        public override string ToString()
        {
            return string.Format("{0} - [{1},{2}] ({3} x {4} px), ({5} ,{6} bytes)", this.Name, this.Extension, this.ImageFormat, this.Width, this.Height, this.SizeHumanReadable, this.SizeInBytes);
        }
    }

    /// <summary>
    /// Represents an image format type
    /// </summary>
    public enum ImageFormatType
    {
        /// <summary>
        /// JPEG
        /// </summary>
        Jpeg,

        /// <summary>
        /// PNG
        /// </summary>
        Png,

        /// <summary>
        /// GIF
        /// </summary>
        Gif,

        /// <summary>
        /// SVG
        /// </summary>
        Svg,

        /// <summary>
        /// Not known format
        /// </summary>
        Unknown,

        /// <summary>
        /// WEBP
        /// </summary>
        Webp
    }
}