using System.Globalization;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helping for dealing with cultures, regions and currencies etc.
    /// </summary>
    public static class CultureHelper
    {
        /// <summary>
        /// Gets the region info for a given culture. This contains stuff like curreny formats etc.
        /// </summary>
        /// <param name="culture">The culture</param>
        /// <returns>The region info</returns>
        public static RegionInfo GetRegionForCulture(CultureInfo culture)
        {
            return new RegionInfo(culture.LCID);
        }
    }
}