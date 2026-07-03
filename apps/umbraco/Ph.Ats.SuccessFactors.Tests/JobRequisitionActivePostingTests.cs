using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Tests
{
    /// <summary>
    /// Covers <see cref="JobModelExtensions.HasActiveExternalPosting"/> — the predicate the
    /// import pipeline uses to filter out requisitions that look "Live" administratively
    /// but have no active external posting.
    /// </summary>
    [TestClass]
    public class JobRequisitionActivePostingTests
    {
        private static readonly DateTime Now = new(2026, 5, 12, 0, 0, 0, DateTimeKind.Utc);

        [TestMethod]
        public void HasActiveExternalPosting_ReturnsFalse_WhenPostingsCollectionIsNull()
        {
            var job = MakeJob(postings: null);

            Assert.IsFalse(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_ReturnsFalse_WhenPostingsCollectionIsEmpty()
        {
            var job = MakeJob([]);

            Assert.IsFalse(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        [DataRow("1")]
        [DataRow("Posted")]
        [DataRow("Success")]
        [DataRow("2")]
        [DataRow("Updated")]
        [DataRow("6")]
        [DataRow("Reposted")]
        public void HasActiveExternalPosting_AcceptsLivePostingStatusValues(string status)
        {
            var job = MakeJob([
                Posting(boardId: "_external", status: status, end: Now.AddDays(30))
            ]);

            Assert.IsTrue(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        [DataRow("0")]
        [DataRow("3")]
        [DataRow("Deleted")]
        [DataRow("7")]
        [DataRow("Expired")]
        [DataRow("4")]
        [DataRow("Pending")]
        [DataRow("")]
        public void HasActiveExternalPosting_RejectsNonLivePostingStatusValues(string status)
        {
            var job = MakeJob([
                Posting(boardId: "_external", status: status, end: Now.AddDays(30))
            ]);

            Assert.IsFalse(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_RejectsExpiredEndDate()
        {
            var job = MakeJob([
                Posting(boardId: "_external", status: "Posted", end: Now.AddDays(-1))
            ]);

            Assert.IsFalse(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_AcceptsNullEndDate()
        {
            // SAP allows postings without an end date — treat as open-ended.
            var job = MakeJob([
                Posting(boardId: "_external", status: "Posted", end: null)
            ]);

            Assert.IsTrue(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_RejectsEndDateExactlyEqualToNow()
        {
            // Boundary: a posting whose end date is "now" is no longer accepting candidates.
            var job = MakeJob([
                Posting(boardId: "_external", status: "Posted", end: Now)
            ]);

            Assert.IsFalse(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_IgnoresInternalAndPrivateBoards()
        {
            // Only _external counts. We have observed _internal, _private_internal, _private_external
            // in the wild — none of those mean the job is accepting external candidates.
            var job = MakeJob([
                Posting("_internal", "Posted", Now.AddDays(30)),
                Posting("_private_external", "Posted", Now.AddDays(30)),
                Posting("_private_internal", "Posted", Now.AddDays(30))
            ]);

            Assert.IsFalse(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_ReturnsTrue_WhenAtLeastOneExternalIsActive()
        {
            // Mixed bag — three expired/deleted plus one good one. Should pass on the good one.
            var job = MakeJob([
                Posting("_external", "Deleted", null),
                Posting("_external", "Expired", Now.AddDays(-5)),
                Posting("_internal", "Posted", Now.AddDays(30)),
                Posting("_external", "Updated", Now.AddDays(10))
            ]);

            Assert.IsTrue(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_IsCaseInsensitiveOnBoardId()
        {
            // SAP returns "_external" lower-case in practice but be defensive.
            var job = MakeJob([
                Posting("_External", "Posted", Now.AddDays(30))
            ]);

            Assert.IsTrue(job.HasActiveExternalPosting(Now));
        }

        [TestMethod]
        public void HasActiveExternalPosting_IsCaseInsensitiveOnStatus()
        {
            var job = MakeJob([
                Posting("_external", "posted", Now.AddDays(30))
            ]);

            Assert.IsTrue(job.HasActiveExternalPosting(Now));
        }

        private static JobRequisition MakeJob(IList<JobRequisitionPosting>? postings)
        {
            return new JobRequisition
            {
                JobReqId = "7654",
                Country = "GB",
                Deleted = "Not Deleted",
                Status = "1",
                JobReqPostings = postings == null
                    ? null
                    : new SapListWrapper<JobRequisitionPosting> { Results = postings.ToList() }
            };
        }

        private static JobRequisitionPosting Posting(string boardId, string status, DateTime? end)
        {
            return new JobRequisitionPosting
            {
                BoardId = boardId,
                PostingStatus = status,
                PostStartDate = Now.AddDays(-30),
                PostEndDate = end
            };
        }
    }
}
