using Ph.BasePackage.Email;
using System.Net.Mail;

namespace Ph.Tests.BasePackage.Core
{
    /// <summary>
    /// Testing the <see cref="EmailMessage"/> class
    /// </summary>
    [TestClass()]
    public class EmailMessageTests
    {
        private const string testEmailTo = "to@example.com";

        private const string testSubject = "This is a test subject line";

        private const string testEmailBody = "<h1>This is the email body</h1>\n\n<p>Here is some content</p>";

        /// <summary>
        /// Test constructing with a string email to address
        /// </summary>
        [TestMethod()]
        public void EmailMessage_ConstructorString()
        {
            EmailMessage message = new(testEmailTo, testSubject, testEmailBody);

            Assert.AreEqual(testEmailTo, message.To.First().Address);

            Assert.AreEqual(testEmailBody, message.Body);

            Assert.AreEqual(testSubject, message.Subject);
        }

        /// <summary>
        /// Test constructing with a <see cref="MailAddress"/>
        /// </summary>
        [TestMethod()]
        public void EmailMessage_ConstructorMailAddress()
        {
            var mailAddress = new MailAddress(testEmailTo);

            EmailMessage message = new(mailAddress, testSubject, testEmailBody);

            Assert.AreSame(mailAddress, message.To.First());

            Assert.AreEqual(testEmailTo, message.To.First().Address);

            Assert.AreEqual(testEmailBody, message.Body);

            Assert.AreEqual(testSubject, message.Subject);
        }

        /// <summary>
        /// Test constructing with multiple <see cref="MailAddress"/> items
        /// </summary>
        [TestMethod()]
        public void EmailMessage_ConstructorMultipleAddresses()
        {
            var addresses = new List<MailAddress>()
            {
                new("one@example.com"),
                new("two@example.com", "Two"),
                new("three@example.com")
            };

            EmailMessage message = new(addresses, testSubject, testEmailBody);

            message.To.Add(new MailAddress("four@example.com"));

            Assert.HasCount(4, message.To);

            Assert.AreEqual("four@example.com", message.To.Last().Address);
        }
    }
}