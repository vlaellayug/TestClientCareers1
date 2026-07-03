using Ph.BasePackage.Helpers;
using Ph.ConfigProviders.Services;

namespace Ph.Tests.ConfigProviders
{
    [TestClass]
    public class DatabaseFileSettingsServiceTests
    {
        [TestMethod]
        public void EncryptedFileBytes_DecryptByteIdentically_AndHashMatches()
        {
            byte[] original = [0, 1, 2, 3, 254, 255, 42, 10, 13];
            using SimpleEncryption encryption = new("unit-test-key");

            var encrypted = encryption.Encrypt(original);
            var decrypted = encryption.Decrypt(encrypted);

            CollectionAssert.AreEqual(original, decrypted);
            Assert.AreEqual(DatabaseSettingsService.GetSha256Hash(original), DatabaseSettingsService.GetSha256Hash(decrypted));
        }
    }
}
