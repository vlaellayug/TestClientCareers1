using Ph.BasePackage.Services;

namespace Ph.Gts.Api.Services
{
    /// <summary>
    /// Used to validate identifiers for GTS
    /// </summary>
    public class GtsValidIdentifierService : IValidIdentifierService
    {
        private const int MaxIdLength = 220; // max length for a job ID

        /// <summary>
        /// Ensures the ID is valid for GTS and doesn't exceed 225 characters and trims whitespace
        /// </summary>
        /// <param name="id">The job requisitionId to check</param>
        /// <returns>A valid requisitionId</returns>
        /// <exception cref="InvalidOperationException"></exception>
        public string EnsureValidIdentifier(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new InvalidOperationException("The ID for the key cannot be null or empty");
            }

            // And ID can't be more than 225 chars - https://cloud.google.com/talent-solution/job-search/docs/jobs

            if (id.Length > MaxIdLength)
            {
                return id[..MaxIdLength];
            }

            return id.Trim();
        }

        /// <summary>
        /// Ensures the ID is valid for GTS and doesn't exceed 225 characters
        /// </summary>
        /// <param name="id">The requisition Id</param>
        /// <returns>True if valid; otherwise false</returns>
        public bool IsValidIdentifier(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length > MaxIdLength)
            {
                return false;
            }

            return true;
        }
    }
}
