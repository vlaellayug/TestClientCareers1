using Ph.Ats.Greenhouse.Models;
using Ph.Ats.Greenhouse.Services;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// Extensions to get custom Greenhouse metadata values based on IDs
    /// </summary>
    /// <remarks>
    /// These are just examples. Add your own custom extensions here with the correct IDs for your implementation
    /// </remarks>
    public static class GreenhouseMetadataExtensions
    {

        // These are just examples - you will need to change the IDs to match your implementation

        public static bool GetRemoteStatus(this IEnumerable<Metadata> metadataList)
        {
            return metadataList.GetMetadataBoolValue(15907647002);
        }

        public static CurrencyRange? GetCurrencyRange(this IEnumerable<Metadata> metadataList)
        {
            return metadataList.GetMetadataValue<CurrencyRange?>(4013991002);
        }

        public static string? GetEmploymentType(this IEnumerable<Metadata> metadataList)
        {
            return metadataList.GetMetadataStringValue(4010145002);
        }

        public static string? GetBrand(this IEnumerable<Metadata> metadataList)
        {
            return metadataList.GetMetadataStringValue(19273948002);
        }
    }
}
