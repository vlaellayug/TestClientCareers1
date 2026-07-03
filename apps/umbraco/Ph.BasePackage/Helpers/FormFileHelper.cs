using Microsoft.AspNetCore.Http;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper for uploaded form files
    /// </summary>
    public static class FormFileHelper
    {
        /// <summary>
        /// Creates an IFormFile from a file on disk (for testing purposes)
        /// </summary>
        /// <param name="filePath">The path to the file</param>
        /// <returns>A IFormFile instance</returns>
        /// <exception cref="FileNotFoundException"></exception>
        public static async Task<IFormFile> CreateFormFileAsync(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                throw new FileNotFoundException("Please provide a valid file path.", filePath);
            }

            string contentType = ContentTypeMapper.GetContentTypeForExtension(filePath);

            var memoryStream = new MemoryStream();
            using (var stream = new FileStream(filePath, FileMode.Open))
            {
                await stream.CopyToAsync(memoryStream);
            }
            memoryStream.Position = 0; // Reset the stream position to the beginning

            var formFile = new FormFile(
                baseStream: memoryStream,
                baseStreamOffset: 0,
                length: memoryStream.Length,
                name: "file", // This is the name of the form field
                fileName: Path.GetFileName(filePath)
            )
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            };

            return formFile;
        }
    }
}
