namespace Ph.Azure.Import.Models
{
    /// <summary>
    /// Represents information about the index capacity of the search service
    /// </summary>
    public sealed class IndexCapacityResponse
    {
        /// <summary>
        /// Gets the number of current indexes
        /// </summary>
        public long Indexes { get; set; }

        /// <summary>
        /// Gets the max number of indexes the service supports
        /// </summary>
        public long Quota { get; set; }

        /// <summary>
        /// Gets the amount of available indexes
        /// </summary>
        public long Remaining => Quota - Indexes;

        /// <summary>
        /// Calculates the percentage used space
        /// </summary>
        public double PercentageUsed => Indexes == 0 || Quota == 0 ? 0 : Math.Round(((double)Indexes / (double)Quota) * 100, 2);

        /// <summary>
        /// Gets the CSS class for the progress bar
        /// </summary>
        public string CssClass
        {
            get
            {
                var pc = this.PercentageUsed;

                return pc switch
                {
                    >= 80 => "danger",
                    > 60 => "warning",
                    > 30 => "info",
                    _ => "success"
                };
            }
        }
    }
}
