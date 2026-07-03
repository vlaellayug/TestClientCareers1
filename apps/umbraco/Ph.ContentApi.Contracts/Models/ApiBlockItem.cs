namespace Ph.ContentApi.Contracts.Models
{
    public class ApiBlockItem
    {
        public ApiBlockItem(ApiElement content, ApiElement? settings)
        {
            Content = content;
            Settings = settings;
        }

        public ApiElement Content { get; }

        public ApiElement? Settings { get; }
    }
}
