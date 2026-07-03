using Ph.BasePackage.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// Default implementation of the ATS configuration service that returns no data
    /// </summary>
    public class DefaultAtsConfigService : IAtsConfigService
    {
        public string EndpointUrl => string.Empty;

        public string Username => string.Empty;

        public string GetConfigJson()
        {
            return string.Empty;
        }
    }
}
