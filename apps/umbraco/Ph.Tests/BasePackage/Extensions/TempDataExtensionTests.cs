using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;

namespace Ph.Tests.BasePackage.Extensions
{

    [TestClass]
    public class TempDataExtensionsTests
    {
        /// <summary>
        /// Helper method to create a mock ITempDataDictionary with a backing dictionary.
        /// This allows us to simulate the behavior of the Put method and the indexer.
        /// </summary>
        /// <param name="initialData">Initial key-value pairs for TempData.</param>
        /// <returns>A tuple containing the mock and the backing dictionary.</returns>
        private static TempDataDictionary GetTempDataDictionary()
        {
            var httpContext = new DefaultHttpContext();
            var tempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

            return tempData;
        }

        /// <summary>
        /// Test when TempData is empty. Should return false.
        /// </summary>
        [TestMethod]
        public void ContainsAlerts_ReturnsFalse_WhenTempDataIsEmpty()
        {
            // Arrange
            var tempData = GetTempDataDictionary();

            // Act
            bool result = tempData.ContainsAlerts();

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void ContainsAlerts_ReturnsTrue_WhenTempDataHasAlerts()
        {
            // Arrange
            var tempData = GetTempDataDictionary();
            tempData.AddAlert(new AlertModel(AlertType.Success, "This is my alert"));

            // Act
            bool result = tempData.ContainsAlerts();

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TempData_AddAndRetrieveAlert()
        {
            // Arrange
            var tempData = GetTempDataDictionary();

            var alert = new AlertModel(AlertType.Success, "This is my alert");

            var key = tempData.AddAlert(alert);
            Assert.IsNotNull(key);

            // Act
            var retrievedModel = tempData.Get<AlertModel>(key);

            // Assert
            Assert.IsNotNull(key);
            Assert.IsNotNull(retrievedModel);
            Assert.AreEqual(alert.Message, retrievedModel.Message);
        }

        [TestMethod]
        public void TempData_AddMultipleAlerts()
        {
            // Arrange
            var tempData = GetTempDataDictionary();

            var alert1 = new AlertModel(AlertType.Success, "This is alert one");
            var alert2 = new AlertModel(AlertType.Danger, "This is alert two");

            var key1 = tempData.AddAlert(alert1);
            var key2 = tempData.AddAlert(alert2);
            Assert.IsNotNull(key1);
            Assert.IsNotNull(key2);

            // Act
            var retrievedModel1 = tempData.Get<AlertModel>(key1);
            var retrievedModel2 = tempData.Get<AlertModel>(key2);
            bool hasAlerts = tempData.ContainsAlerts();

            // Assert
            Assert.IsTrue(hasAlerts);

            Assert.IsNotNull(retrievedModel1);
            Assert.AreEqual(alert1.Message, retrievedModel1.Message);
            Assert.AreEqual(alert1.AlertType, retrievedModel1.AlertType);

            Assert.IsNotNull(retrievedModel2);
            Assert.AreEqual(alert2.Message, retrievedModel2.Message);
            Assert.AreEqual(alert2.AlertType, retrievedModel2.AlertType);
        }
    }
}
