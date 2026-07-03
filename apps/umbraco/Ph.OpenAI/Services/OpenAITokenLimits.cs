namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Represents various limits we can set for the API to limit number of tokens consumed
    /// </summary>
    /// <remarks>
    /// These will need to be increaed if using GPT5 or other reasoning models
    /// </remarks>
    public sealed class OpenAITokenLimits
    {
        public int ArticleTokenLimit { get; set; } = 2048;

        public int LargeTokenLimit { get; set; } = 1024;

        public int MediumTokenLimit { get; set; } = 512;

        public int SmallTokenLimit { get; set; } = 256;
    }
}
