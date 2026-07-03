using Ph.Ats.WorkdayDirect.Models;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    /// <summary>
    /// Covers the UsePostingLocation behaviour on the requisition mapping. The requisition carries both a
    /// real location (Primary_Location_Reference) and a posting location (Primary_Job_Posting_Location_Reference).
    /// When UsePostingLocation is on, the posting location is preferred, falling back to the real location when
    /// no posting location is present. The same logic applies to the additional location lists.
    /// </summary>
    [TestClass]
    public sealed class WorkdayLocationMappingTests
    {
        [TestMethod]
        public void ToWorkdayJob_UsePostingLocation_PrefersPrimaryPostingLocation()
        {
            var req = WorkdayTestData.CreateRequisitionWithLocations(
                primaryLocationId: "WVRMT",
                primaryPostingLocationId: "Charleston, WV, US");

            var job = req.ToWorkdayJob(usePostingLocation: true);

            Assert.AreEqual("Charleston, WV, US", job.PrimaryLocation?.Value);
            Assert.AreEqual("wid-Charleston, WV, US", job.PrimaryLocation?.Id);
        }

        [TestMethod]
        public void ToWorkdayJob_UsePostingLocation_FallsBackToPrimaryLocation_WhenNoPostingLocation()
        {
            var req = WorkdayTestData.CreateRequisitionWithLocations(
                primaryLocationId: "WVRMT",
                primaryPostingLocationId: null);

            var job = req.ToWorkdayJob(usePostingLocation: true);

            Assert.AreEqual("WVRMT", job.PrimaryLocation?.Value);
        }

        [TestMethod]
        public void ToWorkdayJob_PostingLocationOff_UsesPrimaryLocation_EvenWhenPostingLocationPresent()
        {
            var req = WorkdayTestData.CreateRequisitionWithLocations(
                primaryLocationId: "WVRMT",
                primaryPostingLocationId: "Charleston, WV, US");

            var job = req.ToWorkdayJob(usePostingLocation: false);

            Assert.AreEqual("WVRMT", job.PrimaryLocation?.Value);
        }

        [TestMethod]
        public void ToWorkdayJob_UsePostingLocation_PrefersAdditionalPostingLocations()
        {
            var req = WorkdayTestData.CreateRequisitionWithLocations(
                primaryLocationId: "WVRMT",
                primaryPostingLocationId: "Charleston, WV, US",
                additionalLocationIds: ["AUSTN"],
                additionalPostingLocationIds: ["Austin, TX, US"]);

            var job = req.ToWorkdayJob(usePostingLocation: true);

            CollectionAssert.AreEqual(
                new[] { "Austin, TX, US" },
                job.AdditionalLocations.Select(l => l.Value).ToArray());
        }

        [TestMethod]
        public void ToWorkdayJob_UsePostingLocation_FallsBackToAdditionalLocations_WhenNoPostingLocations()
        {
            var req = WorkdayTestData.CreateRequisitionWithLocations(
                primaryLocationId: "WVRMT",
                primaryPostingLocationId: "Charleston, WV, US",
                additionalLocationIds: ["AUSTN"],
                additionalPostingLocationIds: null);

            var job = req.ToWorkdayJob(usePostingLocation: true);

            CollectionAssert.AreEqual(
                new[] { "AUSTN" },
                job.AdditionalLocations.Select(l => l.Value).ToArray());
        }

        [TestMethod]
        public void ToWorkdayJob_PostingLocationOff_UsesAdditionalLocations()
        {
            var req = WorkdayTestData.CreateRequisitionWithLocations(
                primaryLocationId: "WVRMT",
                primaryPostingLocationId: "Charleston, WV, US",
                additionalLocationIds: ["AUSTN"],
                additionalPostingLocationIds: ["Austin, TX, US"]);

            var job = req.ToWorkdayJob(usePostingLocation: false);

            CollectionAssert.AreEqual(
                new[] { "AUSTN" },
                job.AdditionalLocations.Select(l => l.Value).ToArray());
        }
    }
}
