using System.Security.Cryptography;
using System.Text;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Base class for generating hash "fingerprints"
    /// </summary>
    public abstract class HashCodeGeneratorBase : IHashCodeGenerator
    {
        /// <summary>
        /// Generates a fast hash of the given string input (by default using SH1 hashing algorithm)
        /// </summary>
        /// <remarks>
        /// This shouldn't be used for anything really secure! It's for comparison only.
        /// </remarks>
        /// <param name="input">The string input</param>
        /// <returns>A string hash code</returns>
        public virtual string CreateHashForString(string input)
        {
            return Sha1Hash(input);
        }

        /// <summary>
        /// Generates a simple unique hash based on the object's properties
        /// </summary>
        /// <param name="obj">The object</param>
        /// <returns>An SH1 hash code</returns>
        /// <remarks>
        /// This can be used to see if the state of an object has changed significantly
        /// </remarks>
        public abstract string CreateHashForObject(object obj);

        /// <summary>
        /// Generates a fast SHA1 hash of the given string input
        /// </summary>
        /// <remarks>
        /// This shouldn't be used for anything really secure! It's for comparison only.
        /// </remarks>
        /// <param name="input">The string input</param>
        /// <returns>A string hash code</returns>
        private static string Sha1Hash(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            var hash = SHA1.HashData(Encoding.UTF8.GetBytes(input));

            var sb = new StringBuilder(hash.Length * 2);

            foreach (byte b in hash)
            {
                sb.Append(b.ToString("X2"));
            }

            return sb.ToString();
        }
    }
}
