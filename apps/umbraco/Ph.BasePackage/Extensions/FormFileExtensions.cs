using Microsoft.AspNetCore.Http;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions for form file uploads
    /// </summary>
    public static class FormFileExtensions
    {
        /// <summary>
        /// Converts a posted file into a byte array
        /// </summary>
        /// <param name="postedFile">The posted file</param>
        /// <returns>The raw bytes</returns>
        public static byte[] ToBytes(this IFormFile postedFile)
        {
            ArgumentNullException.ThrowIfNull(postedFile);

            byte[] fileBytes;

            using (var memoryStream = new MemoryStream())
            {
                postedFile.CopyTo(memoryStream);
                fileBytes = memoryStream.GetBuffer();
            }

            return fileBytes;
        }

        /// <summary>
        /// Converts a posted file into a byte array asynchronously
        /// </summary>
        /// <param name="postedFile">The posted file</param>
        /// <returns>The raw bytes</returns>
        public async static Task<byte[]> ToBytesAsync(this IFormFile postedFile)
        {
            ArgumentNullException.ThrowIfNull(postedFile);

            byte[] fileBytes;

            using (var memoryStream = new MemoryStream())
            {
                await postedFile.CopyToAsync(memoryStream);
                fileBytes = memoryStream.GetBuffer();
            }

            return fileBytes;
        }

    }
}