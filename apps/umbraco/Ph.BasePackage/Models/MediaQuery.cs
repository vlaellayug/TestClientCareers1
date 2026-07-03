namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Defines a media query that can be passed (as part of a collection) to the <see cref="TagHelpers.PictureTagHelper"/>
    /// </summary>
    public sealed class MediaQuery
    {
        /// <summary>
        /// Instantiate a new query with the media query and the name of the crop
        /// </summary>
        /// <param name="query">The media query</param>
        /// <param name="crop">The crop name</param>
        /// <param name="width">The optional crop width</param>
        /// <param name="height">The optional crop height</param>
        /// <param name="scale">The optional scale multiplier (e.g., 2 for 2x images)</param>
        public MediaQuery(string query, string crop, int? width = null, int? height = null, int? scale = null)
        {
            if (scale < 1) scale = null;
            if (width < 1) width = null;
            if (height < 1) height = null;

            this.Query = query;
            this.Crop = crop;
            this.Width = width;
            this.Height = height;
            this.Scale = scale;
        }

        /// <summary>
        /// Instantiate a new query with the media query, crop name, and scale
        /// </summary>
        /// <param name="query">The media query</param>
        /// <param name="crop">The crop name</param>
        /// <param name="scale">The scale multiplier (e.g., 2 for 2x images)</param>
        public MediaQuery(string query, string crop, int scale) : this(query, crop, null, null, scale)
        {
        }

        /// <summary>
        /// Get the media query
        /// </summary>
        public string Query { get; private set; }

        /// <summary>
        /// Get the crop name
        /// </summary>
        public string Crop { get; private set; }

        /// <summary>
        /// Get the optional crop width
        /// </summary>
        public int? Width { get; private set; }

        /// <summary>
        /// Get the optional crop height
        /// </summary>
        public int? Height { get; private set; }

        /// <summary>
        /// Get the optional scale multiplier (e.g., 2 for 2x images)
        /// </summary>
        public int? Scale { get; private set; }
    }
}
