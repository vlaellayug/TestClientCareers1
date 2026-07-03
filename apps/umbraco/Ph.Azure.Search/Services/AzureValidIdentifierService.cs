using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// Used to validate identifiers for Azure Search
    /// </summary>
    public sealed class AzureValidIdentifierService : IValidIdentifierService
    {
        /// <summary>
        /// Strips invalid chars from a string and trims it to ensure it's a valid Azure search document Key
        /// Also makes lower case so works with URL provider.
        /// </summary>
        /// <param name="id">The key ID</param>
        /// <returns>A fixed key</returns>
        /// <remarks>
        /// Keys can only contain letters, digits, underscore (_), dash (-), or equal sign (=)
        /// </remarks>
        public string EnsureValidIdentifier(string id)
        {
            return AzureDocumentHelper.EnsureValidAzureKey(id);
        }

        /// <summary>
        /// Test if the ID "key" used for an Azure Document is valid - Keys can only contain letters, digits, underscore (_), dash (-), or equal sign (=)
        /// We also limit this to 64 as this seems reasonable, but in practice they can be up to 1024 if needed.
        /// </summary>
        /// <param name="id">The ID key to test</param>
        /// <returns>True if valid; otherwise false</returns>
        public bool IsValidIdentifier(string id)
        {
            return AzureDocumentHelper.IsValidAzureKey(id);
        }
    }
}