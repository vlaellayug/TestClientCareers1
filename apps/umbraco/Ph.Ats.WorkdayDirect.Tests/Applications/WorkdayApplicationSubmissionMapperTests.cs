using Ph.Ats.WorkdayDirect.EasyApply;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.Ats.WorkdayDirect.Tests.Applications
{
    [TestClass]
    public sealed class WorkdayApplicationSubmissionMapperTests
    {
        private static ApplicationSubmitRequest BuildRequest(string email) =>
            new()
            {
                FormId = "workday-test",
                JobId = "r0000001",
                Values =
                [
                    new ApplicationSubmissionValueDto { FieldId = "firstName", Name = "firstName", Value = "Jane" },
                    new ApplicationSubmissionValueDto { FieldId = "lastName",  Name = "lastName",  Value = "Smith" },
                    new ApplicationSubmissionValueDto { FieldId = "emailAddress", Name = "emailAddress", Value = email }
                ]
            };

        [TestMethod]
        [DataRow("jane.smith@gmail.com")]
        [DataRow("jane.smith@company.co.uk")]
        [DataRow("candidate@workday-test.invalid")]
        [DataRow("testing@gmail.com")]        // "testing" local part is only blocked on a blocked domain
        [DataRow("test.user@gmail.com")]      // not an exact match on "test"
        public void Map_AllowsValidEmailAddresses(string email)
        {
            var mapper = new WorkdayApplicationSubmissionMapper();
            var result = mapper.Map(BuildRequest(email));
            Assert.AreEqual(email, result.Candidate.EmailAddress);
        }

        [TestMethod]
        [DataRow("test@test.com")]            // blocked local + blocked domain
        [DataRow("test@example.com")]         // blocked local + blocked domain
        [DataRow("test@testing.com")]         // blocked local + blocked domain
        [DataRow("test@testmail.com")]        // blocked local + blocked domain
        [DataRow("test@gmail.com")]           // blocked local, any domain
        [DataRow("testing@test.com")]         // "testing" local + blocked domain
        [DataRow("testing@example.com")]      // "testing" local + blocked domain
        [DataRow("jane@example.com")]         // any local on a blocked domain
        [DataRow("jane@testmail.com")]        // any local on a blocked domain
        public void Map_ThrowsForBlockedEmailAddresses(string email)
        {
            var mapper = new WorkdayApplicationSubmissionMapper();
            var ex = Assert.ThrowsExactly<InvalidOperationException>(() => mapper.Map(BuildRequest(email)));
            StringAssert.Contains(ex.Message, "valid personal email address");
        }
    }
}
