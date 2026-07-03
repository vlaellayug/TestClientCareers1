using Ph.Jobs.Contracts;

namespace Ph.Modules.Extensions
{
    public static class LocationExtensions
    {
        /// <summary>
        /// Used to format a <see cref="AzureJobLocation"/> for display
        /// </summary>
        /// <param name="location">The location</param>
        /// <returns>A formatted string</returns>
        /// <remarks>
        /// You can modify this to format how you like
        /// </remarks>
        public static string ToDisplayString(this AzureJobLocation location)
        {
            return location.City ?? location.Identifier;
        }
    }
}
