namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents validation rules for a filter field
    /// </summary>
    public class FilterValidation
    {
        /// <summary>
        /// Gets or sets the minimum value (for Range/Textbox)
        /// </summary>
        public int? Min { get; set; }

        /// <summary>
        /// Gets or sets the maximum value (for Range/Textbox)
        /// </summary>
        public int? Max { get; set; }

        /// <summary>
        /// Gets or sets the maximum length (for Textbox)
        /// </summary>
        public int? MaxLength { get; set; }

        /// <summary>
        /// Gets or sets whether this field is required
        /// </summary>
        public bool Required { get; set; }
    }
}
