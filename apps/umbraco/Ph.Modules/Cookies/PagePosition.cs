namespace Ph.Modules.Cookies
{
    /// <summary>
    /// Represents the position in the document the script should be added
    /// </summary>
    public enum PagePosition
    {
        /// <summary>
        /// Any position
        /// </summary>
        All,

        /// <summary>
        /// The document HEAD
        /// </summary>
        Head,

        /// <summary>
        /// The start of the document BODY
        /// </summary>
        Body,

        /// <summary>
        /// The end of the document BODY
        /// </summary>
        Footer
    };
}
