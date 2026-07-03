namespace Ph.BasePackage.Models
{
    /// <summary>
    /// The output format of the image
    /// http://imageprocessor.org/imageprocessor-web/imageprocessingmodule/format/
    /// </summary>
    public enum FormatMode
    {
        /// <summary>
        /// Output as JPEG
        /// </summary>
        Jpg,

        /// <summary>
        /// Output as GIF
        /// </summary>
        Gif,

        /// <summary>
        /// Output as 24 bit PNG (transparency)
        /// </summary>
        Png,

        /// <summary>
        /// Output as WebP
        /// </summary>
        Webp,

        /// <summary>
        /// Output without resampling or formatting
        /// </summary>
        Original
    }
}