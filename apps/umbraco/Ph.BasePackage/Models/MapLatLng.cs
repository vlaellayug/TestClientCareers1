namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a map co-ordinate with a zoom level (eg. Google Map)
    /// </summary>
    public record class MapLatLng : LatLng
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MapLatLng"/> class.
        /// </summary>
        /// <param name="latitude">The latitude</param>
        /// <param name="longitude">The longitude</param>
        /// <param name="zoom">The zoom level</param>
        public MapLatLng(double latitude, double longitude, int zoom) : base(latitude, longitude)
        {
            if (zoom < 0)
            {
                zoom = 0;
            }

            this.Zoom = zoom;
        }

        /// <summary>
        /// Get or set the zoom level of the map
        /// </summary>
        public int Zoom { get; set; }

        /// <summary>
        /// Displays the lat long and zoom level as a comma-separated string
        /// </summary>
        /// <returns>A string representation of the lat long and zoom level</returns>
        public override string ToString()
        {
            return String.Format("{0},{1},{2}", this.Latitude, this.Longitude, this.Zoom);
        }
    }
}