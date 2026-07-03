namespace Ph.Modules
{
    /// <summary>
    /// Image crop aliases. These should match the FED sizes.
    /// </summary>
    public static class Crop
    {
        /// <summary>
        /// Summary (800 x 600 4:3) image crop alias
        /// </summary>
        public const string Summary = "Summary";

        /// <summary>
        /// Mast (1600 x 900 16:9) image crop alias
        /// </summary>
        public const string Mast = "Mast";

        /// <summary>
        /// Narrow (1600 x 800 2:1) image crop alias
        /// </summary>
        public const string Wide = "Wide";

        /// <summary>
        /// Square (800 x 800 1:1) image crop alias
        /// </summary>
        public const string Square = "Square";

        /// <summary>
        /// Vertical (800 x 1200 2:3) portrait image crop alias
        /// </summary>
        public const string Portrait = "Portrait";

        /// <summary>
        /// Vertical (1200 x 630 - almost 2:1) landscape image for social sharing
        /// </summary>
        public const string Share = "Share";
    }
}