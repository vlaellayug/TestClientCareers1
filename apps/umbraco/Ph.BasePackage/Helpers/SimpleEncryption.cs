using System.Security.Cryptography;
using System.Text;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Lightweight encryption using AES Managed
    /// </summary>
    public class SimpleEncryption : IDisposable
    {
        private static readonly byte[] key = [35, 46, 122, 131, 12, 251, 31, 42, 124, 153, 27, 166, 132, 112, 222, 119, 231, 24, 3, 14, 115, 153, 26, 29, 181, 26, 17, 244, 130, 236, 53, 211];
        private static readonly byte[] vector = [19, 24, 1, 121, 223, 139, 213, 99, 31, 24, 22, 11, 29, 19, 212, 158];

        private readonly ICryptoTransform encryptor;
        private readonly ICryptoTransform decryptor;
        private readonly UTF8Encoding encoder;
        private readonly Aes aes;
        private bool disposedValue = false; // To detect redundant calls

        public SimpleEncryption() : this(key)
        {
        }

        public SimpleEncryption(string key) : this(GetBytesFromString(key, 32))
        {
        }

        /// <summary>
        /// Instantiates the encrypter using AES Managed encryption
        /// </summary>
        public SimpleEncryption(byte[] key)
        {
            var managed = Aes.Create() ?? throw new InvalidOperationException("Cannot create AesManaged");
            aes = managed;

            encryptor = aes.CreateEncryptor(key, vector);
            decryptor = aes.CreateDecryptor(key, vector);
            encoder = new UTF8Encoding();
        }

        /// <summary>
        /// Encrypts a string
        /// </summary>
        /// <param name="unencrypted">The original text</param>
        /// <returns>An encrypted string</returns>
        public string Encrypt(string unencrypted)
        {
            return Convert.ToBase64String(Encrypt(encoder.GetBytes(unencrypted)));
        }

        /// <summary>
        /// Decrypts a string
        /// </summary>
        /// <param name="encrypted">The encrypted string</param>
        /// <returns>A decrypted string</returns>
        public string Decrypt(string encrypted)
        {
            return encoder.GetString(Decrypt(Convert.FromBase64String(encrypted)));
        }

        /// <summary>
        /// Encrypts a byte array
        /// </summary>
        /// <param name="buffer">The bytes to encode</param>
        /// <returns>The encoded bytes</returns>
        public byte[] Encrypt(byte[] buffer)
        {
            return Transform(buffer, encryptor);
        }

        /// <summary>
        /// Decrypts a byte array
        /// </summary>
        /// <param name="buffer">The bytes to decrypt</param>
        /// <returns>The decrypyted bytes</returns>
        public byte[] Decrypt(byte[] buffer)
        {
            return Transform(buffer, decryptor);
        }

        private static byte[] Transform(byte[] buffer, ICryptoTransform transform)
        {
            using (MemoryStream stream = new())
            {
                using (CryptoStream cs = new(stream, transform, CryptoStreamMode.Write))
                {
                    cs.Write(buffer, 0, buffer.Length);
                }

                return stream.ToArray();
            }
        }

        /// <summary>
        /// The encryption key has to be 32 or 64 or 128 bytes so we ensure that when we have a string it matches the length
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="length">The length (defaults to 32)</param>
        /// <returns>A byte array of length size</returns>
        private static byte[] GetBytesFromString(string key, int length = 32)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key), "The key cannot be null or empty");
            }

            StringBuilder bufferKey = new(key);

            while (bufferKey.Length < length)
            {
                bufferKey.Append(key);
            }

            var bytes = Encoding.ASCII.GetBytes(bufferKey.ToString());
            var bytesSpan = new Span<byte>(bytes);

            if (bytes.Length > length)
            {
                var sliced = bytesSpan[..length];
                return sliced.ToArray();
            }

            return bytes;
        }

        #region IDisposable Support

        /// <summary>
        /// Disposes of resources
        /// </summary>
        /// <param name="disposing">Check whether disposing</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    aes?.Dispose();
                }

                disposedValue = true;
            }
        }

        /// This code added to correctly implement the disposable pattern.
        public void Dispose()
        {
            Dispose(true);
        }

        #endregion IDisposable Support
    }
}