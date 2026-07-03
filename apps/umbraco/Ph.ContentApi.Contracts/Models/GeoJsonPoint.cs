using Ph.ContentApi.Contracts.Attributes;

namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Represents a GeoJSON Point geometry as output by MicrosoftSpatialGeoJsonConverter
    /// </summary>
    [SwaggerSchema]
    public class GeoJsonPoint
    {
        /// <summary>
        /// The GeoJSON geometry type (always "Point")
        /// </summary>
        public string Type { get; set; } = "Point";

        /// <summary>
        /// The coordinates as [longitude, latitude]
        /// </summary>
        public double[] Coordinates { get; set; } = [];
    }
}
