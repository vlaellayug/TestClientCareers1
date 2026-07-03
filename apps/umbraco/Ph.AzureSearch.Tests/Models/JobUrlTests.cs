using Ph.Jobs.Contracts;

namespace Ph.AzureSearch.Tests.Models
{
    [TestClass()]
    public class JobUrlTests
    {
        [TestMethod()]
        public void JobUrl_IsEmpty()
        {
            var jobUrl = new AzureJobUrl();

            Assert.IsFalse(jobUrl.HasUrl());
        }

        [TestMethod()]
        public void JobUrl_IsDefault()
        {
            var jobUrl = new AzureJobUrl();

            Assert.AreEqual("#", jobUrl.Url);
            Assert.IsFalse(jobUrl.HasUrl());
        }

        [TestMethod()]
        public void JobUrl_HasUrl()
        {
            var jobUrl = new AzureJobUrl()
            {
                Culture = "en-US",
                Url = "/en/jobs/r00405-3/senior-hr-representative-tf-demo/"
            };

            Assert.IsTrue(jobUrl.HasUrl());
        }
    }
}
