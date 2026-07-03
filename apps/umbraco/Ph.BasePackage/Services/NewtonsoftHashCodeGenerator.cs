using Newtonsoft.Json;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Service for generating hash codes using SH1 and using <see cref="Newtonsoft.Json"/> for serialisation
    /// </summary>
    public sealed class NewtonsoftHashCodeGenerator : HashCodeGeneratorBase
    {
        /// <summary>
        /// Takes an object and generates a unique hashcode fingerprint
        /// </summary>
        /// <param name="obj">The object to hash</param>
        /// <returns>A string hash</returns>
        public override string CreateHashForObject(object obj)
        {
            if (obj == null)
            {
                return string.Empty;
            }

            return this.CreateHashForString(JsonConvert.SerializeObject(obj, Formatting.None));
        }
    }
}
