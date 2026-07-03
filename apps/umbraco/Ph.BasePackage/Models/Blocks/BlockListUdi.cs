using Newtonsoft.Json;

namespace Ph.BasePackage.Models.Blocks
{
    /// <summary>
    /// Used for mocking block list JSON when creating content programatically
    /// </summary>
    public class BlockListUdi //this is a subclass which corresponds to the "Umbraco.BlockList" section in JSON
    {
        [JsonProperty("Umbraco.BlockList")]  //we mock the Umbraco.BlockList name with JsonPropertyAttribute to match the requested JSON structure
        public List<Dictionary<string, string>> ContentUdi { get; set; }

        public BlockListUdi(List<Dictionary<string, string>> items)
        {
            this.ContentUdi = items;
        }

        public BlockListUdi()
        {
            this.ContentUdi = new List<Dictionary<string, string>>();
        }
    }
}
