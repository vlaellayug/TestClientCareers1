using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ph.BasePackage.Models;
using Umbraco.Extensions;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class LatLngTests
    {
        #region Valid Input Tests

        [TestMethod]
        [DataRow("54.232,-12.545", 54.232, -12.545)]
        [DataRow("  90.0 , 180.0  ", 90.0, 180.0)]
        [DataRow("-90,-180", -90.0, -180.0)]
        [DataRow("45,  90.12345", 45.0, 90.12345)]
        [DataRow("0,0", 0.0, 0.0)]
        [DataRow("+45.0,-90.0", 45.0, -90.0)] // Plus sign handling
        [DataRow("54.232,-12.545e0", 54.232, -12.545)]
        [DataRow("54.232,-12.545E+0", 54.232, -12.545)]
        public void TryParse_ValidInputs_ReturnsTrueAndCorrectLatLng(string input, double expectedLat, double expectedLng)
        {
            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsTrue(success, $"Parsing '{input}' should succeed.");
            Assert.IsNotNull(result, $"Result should not be null for input '{input}'.");
            Assert.AreEqual(expectedLat, result!.Latitude, 0.0001, $"Latitude mismatch for input '{input}'.");
            Assert.AreEqual(expectedLng, result!.Longitude, 0.0001, $"Longitude mismatch for input '{input}'.");
        }

        #endregion

        #region Invalid Input Tests

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" ")]
        [DataRow("54.232")]
        [DataRow("54.232,-12.545,100")]
        [DataRow("abc,def")]
        [DataRow("91,0")]        // Invalid latitude
        [DataRow("0,181")]       // Invalid longitude
        [DataRow("54.232;")]     // Incorrect delimiter
        [DataRow(" , ")]
        [DataRow("54.232 , ")]   // Missing longitude
        [DataRow(", -12.545")]   // Missing latitude
        [DataRow("54.232,abc")]
        [DataRow("abc,-12.545")]
        [DataRow("54.232,-12.545,")] // Extra delimiter
        [DataRow("54.232,, -12.545")] // Extra delimiter
        public void TryParse_InvalidInputs_ReturnsFalseAndNull(string? input)
        {
            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsFalse(success, $"Parsing '{input}' should fail.");
            Assert.IsNull(result, $"Result should be null for invalid input '{input}'.");
        }

        #endregion

        #region Edge Case Tests

        [TestMethod]
        public void TryParse_MaximumValidValues_ReturnsTrueAndCorrectLatLng()
        {
            // Arrange
            string input = "90,180";

            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNotNull(result);
            Assert.AreEqual(90.0, result!.Latitude, 0.0001);
            Assert.AreEqual(180.0, result!.Longitude, 0.0001);
        }

        [TestMethod]
        public void TryParse_MinimumValidValues_ReturnsTrueAndCorrectLatLng()
        {
            // Arrange
            string input = "-90,-180";

            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNotNull(result);
            Assert.AreEqual(-90.0, result!.Latitude, 0.0001);
            Assert.AreEqual(-180.0, result!.Longitude, 0.0001);
        }

        [TestMethod]
        public void TryParse_PrecisionTest_ReturnsTrueAndCorrectLatLng()
        {
            // Arrange
            string input = "90.0000,180.0000";

            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNotNull(result);
            Assert.AreEqual(90.0000, result!.Latitude, 0.0001);
            Assert.AreEqual(180.0000, result!.Longitude, 0.0001);
        }

        [TestMethod]
        public void TryParse_ExcessiveWhitespace_ReturnsTrueAndCorrectLatLng()
        {
            // Arrange
            string input = "   54.232   ,   -12.545   ";

            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNotNull(result);
            Assert.AreEqual(54.232, result!.Latitude, 0.0001);
            Assert.AreEqual(-12.545, result!.Longitude, 0.0001);
        }

        [TestMethod]
        public void TryParse_ScientificNotation_ReturnsTrueAndCorrectLatLng()
        {
            // Arrange
            string input = "54.232e0,-12.545E+0";

            // Act
            bool success = LatLng.TryParse(input, out LatLng? result);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNotNull(result);
            Assert.AreEqual(54.232, result!.Latitude, 0.0001);
            Assert.AreEqual(-12.545, result!.Longitude, 0.0001);
        }

        #endregion
    }
}
