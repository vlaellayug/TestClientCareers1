using System.ComponentModel.DataAnnotations;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Models;

namespace Ph.EasyApply.Tests.Validation
{
    [TestClass]
    public sealed class ApplicationRequestValidationTests
    {
        [TestMethod]
        public void SubmitRequest_RequiresJobIdAndFormId()
        {
            var model = new ApplicationSubmitRequest();
            var results = Validate(model);

            Assert.HasCount(2, results);
            CollectionAssert.AreEquivalent(new[] { "A formId is required.", "A jobId is required." }, results.Select(x => x.ErrorMessage).ToArray());
        }

        [TestMethod]
        public void SubmitFile_RequiresValidBase64()
        {
            var model = new ApplicationSubmissionFileDto
            {
                FieldId = "cv",
                Name = "cv",
                FileName = "cv.pdf",
                ContentType = "application/pdf",
                Base64 = "not-base64"
            };

            var results = Validate(model);

            Assert.HasCount(1, results);
            Assert.AreEqual("The base64 payload is invalid.", results[0].ErrorMessage);
        }

        [TestMethod]
        public void JobRoute_RequiresJobId()
        {
            var results = Validate(new ApplicationJobRoute());
            Assert.AreEqual("A jobId is required.", results.Single().ErrorMessage);
        }

        [TestMethod]
        public void StatusQuery_RequiresCandidateIdAndJobId()
        {
            var results = Validate(new ApplicationStatusQuery());
            CollectionAssert.AreEquivalent(new[] { "The CandidateId field is required.", "The JobId field is required." }, results.Select(x => x.ErrorMessage).ToArray());
        }

        private static List<ValidationResult> Validate(object model)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), results, true);
            return results;
        }
    }
}
