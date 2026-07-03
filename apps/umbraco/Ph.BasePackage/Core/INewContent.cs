namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Represents a new content item (eg. job model imported from ATS)
    /// </summary>
    public interface INewContent
    {
        /// <summary>
        /// Gets the unique identifier (primary key)
        /// </summary>
        string Identifier { get; }

        /// <summary>
        /// Gets the content title
        /// </summary>
        string Title { get; }

        /// <summary>
        /// Gets whether the job has been deleted
        /// </summary>
        public bool IsDeleted { get; }
    }
}
