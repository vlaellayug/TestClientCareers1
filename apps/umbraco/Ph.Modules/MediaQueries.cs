using Ph.BasePackage.Models;

namespace Ph.Modules
{
    /// <summary>
    /// Use this to define media queries
    /// </summary>
    public static class MediaQueries
    {
        public static readonly List<MediaQuery> MastQuery =
        [
            new MediaQuery("(min-width: 768px)", Crop.Mast),
            new MediaQuery("(max-width: 767px)", Crop.Portrait)
        ];
    }
}
