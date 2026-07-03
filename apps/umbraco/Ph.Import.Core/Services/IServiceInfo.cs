namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used to get information about the service (Azure, GTS) being used
    /// </summary>
    public interface IServiceInfo
    {
        /// <summary>
        /// Gets a key/value list of information about the implemented service
        /// </summary>
        /// <returns>A dictionary</returns>
        Dictionary<string, string> GetServiceInfo();
    }
}
