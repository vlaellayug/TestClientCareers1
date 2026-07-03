using Ph.BasePackage.Helpers;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class FileHelperTests
    {
        /// <summary>
        /// Tests various valid byte inputs and verifies the expected human-readable file size.
        /// </summary>
        /// <param name="bytes">The file size in bytes.</param>
        /// <param name="expected">The expected human-readable string.</param>
        [TestMethod]
        [DataRow(0, "0 Bytes")]
        [DataRow(1, "1 Bytes")]
        [DataRow(512, "512 Bytes")]
        [DataRow(1023, "1023 Bytes")]
        [DataRow(1024, "1 KB")]
        [DataRow(1536, "1.5 KB")]
        [DataRow(1048576, "1 MB")]
        [DataRow(3145728, "3 MB")]
        [DataRow(5892997120, "5.49 GB")]
        [DataRow(3L * 1024 * 1024 * 1024 * 1024 * 1024, "3 PB")]
        [DataRow(7L * 1024 * 1024 * 1024 * 1024 * 1024 * 1024, "7 EB")]
        [DataRow(123456789, "117.74 MB")]

        public void GetHumanReadableFileSize_ValidInputs_ReturnsExpectedResult(long bytes, string expected)
        {
            // Act
            string result = FileHelper.GetHumanReadableFileSize(bytes);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests that negative byte inputs throw an ArgumentOutOfRangeException.
        /// </summary>
        /// <param name="bytes">The negative file size in bytes.</param>
        [TestMethod]
        [DataRow(-1)]
        [DataRow(-1024)]
        [DataRow(-long.MaxValue)]
        public void GetHumanReadableFileSize_NegativeBytes_ThrowsArgumentOutOfRangeException(long bytes)
        {
            // Act & Assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => FileHelper.GetHumanReadableFileSize(bytes));
        }

        /// <summary>
        /// Tests that byte inputs just below unit thresholds are correctly formatted.
        /// Adjusted expected results to account for rounding in the method.
        /// </summary>
        /// <param name="bytes">The file size in bytes.</param>
        /// <param name="expected">The expected human-readable string.</param>
        [TestMethod]
        [DataRow(1023, "1023 Bytes")]
        [DataRow(1048575, "1 MB")]
        [DataRow(1073741823, "1 GB")]
        [DataRow(1099511627775, "1 TB")] 
        [DataRow(1125899906842623, "1 PB")] 
        [DataRow(1152921504606846975, "1 EB")] 
        public void GetHumanReadableFileSize_JustBelowThresholds_ReturnsExpectedResult(long bytes, string expected)
        {
            // Act
            string result = FileHelper.GetHumanReadableFileSize(bytes);

            // Assert
            Assert.AreEqual(expected, result);
        }
    }
}
