using Newtonsoft.Json;

namespace Ph.BasePackage.Models.Blocks
{
    /// <summary>
    /// Used for mocking block list JSON when creating content programatically
    /// </summary>
    public class BlockList
    {
        [JsonProperty("layout")]
        public BlockListUdi Layout { get; set; } = new BlockListUdi();

        [JsonProperty("contentData")]
        public List<Dictionary<string, string>> ContentData { get; set; } = [];

        [JsonProperty("settingsData ")]
        public List<Dictionary<string, string>> SettingsData { get; set; } = [];
    }
}
