namespace Ph.BasePackage.Helpers
{
    public static class CheckSumHelper
    {
        /// <summary>
        /// Super fast and simple checksum generator - not for anything cryptographic
        /// </summary>
        /// <param name="values">The values to generate the checksum from</param>
        /// <returns>The checksum string</returns>
        /// <exception cref="ArgumentException">At least one value must be provided</exception>
        public static string GenerateChecksum(params string[] values)
        {
            if (values is null || values.Length == 0)
            {
                throw new ArgumentException("At least one value must be provided", nameof(values));
            }

            uint checksum = 0;
            const uint prime = 31;
            const char delimiter = '|';

            unchecked
            {
                for (int i = 0; i < values.Length; i++)
                {
                    string value = values[i] ?? string.Empty;

                    foreach (char c in value)
                    {
                        checksum = checksum * prime + c;
                    }

                    if (i < values.Length - 1)
                    {
                        checksum = checksum * prime + delimiter;
                    }
                }
            }

            // Convert the checksum to a hexadecimal string, padded with zeros if necessary
            return checksum.ToString("x8");
        }
    }
}
