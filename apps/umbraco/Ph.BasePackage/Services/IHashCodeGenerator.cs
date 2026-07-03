namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Represents a class that can generate hash code "fingerprints" from input
    /// </summary>
    public interface IHashCodeGenerator
    {
        /// <summary>
        /// Creates a hash fingerprint from a string
        /// </summary>
        /// <param name="input">The string to hash</param>
        string CreateHashForString(string input);

        /// <summary>
        /// Creates a hash fingerprint from an object
        /// </summary>
        /// <param name="obj">The object to hash</param>
        string CreateHashForObject(object obj);
    }
}
