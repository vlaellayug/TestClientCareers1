namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Represents rich text content with HTML markup and embedded blocks
    /// </summary>
    public class RichTextValue
    {
        public RichTextValue()
        {
                
        }
        public RichTextValue(string markup)
        {
            Markup = markup;
        }

        /// <summary>
        /// The HTML markup content of the rich text
        /// </summary>
        public string Markup { get; set; } = string.Empty;

        /// <summary>
        /// Collection of embedded blocks within the rich text content
        /// </summary>
        public IEnumerable<ApiBlockItem> Blocks { get; set; } = [];
    }
}
