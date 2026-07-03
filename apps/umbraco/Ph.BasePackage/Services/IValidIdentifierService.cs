namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to validate identifiers
    /// </summary>
    public interface IValidIdentifierService
    {
        /// <summary>
        /// Strips invalid chars from a string to ensure it's a valid identifier
        /// </summary>
        /// <param name="id">The ID to verify</param>
        /// <returns>A valid identifier</returns>
        string EnsureValidIdentifier(string id);

        /// <summary>
        /// Validates an identifier to ensure it's the valid format
        /// </summary>
        /// <param name="id">The ID to test</param>
        /// <returns>True if valid; otherwise false</returns>
        bool IsValidIdentifier(string id);
    }
}
