using System.Net;
using FluentAssertions;
using Moq;
using Ph.Ats.Ashby.Models;
using Ph.Ats.Ashby.Services;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.Import.Ats.Ashby;
using Ph.Rest;

namespace Ph.Ats.Ashby.Tests
{
    /// <summary>
    /// Verifies the summary-skip wiring on <see cref="AshbyVacancyService"/>: that summaries project the
    /// source-side <see cref="AshbyJobBase.UpdatedAt"/> timestamp, that the details-by-ids path forwards to the
    /// board service correctly, and that the empty-ids short-circuit avoids making any external calls.
    /// </summary>
    [TestClass]
    public class AshbyVacancyServiceSignalsTests
    {
        [TestMethod]
        public async Task GetSummariesAsync_ProjectsUpdatedAtAsUtcOffset()
        {
            var board = new Mock<IAshbyJobBoardService>(MockBehavior.Strict);
            var listed = new List<AshbyJobPosting>
            {
                new() { Id = "a", UpdatedAt = new DateTime(2026, 5, 22, 10, 0, 0, DateTimeKind.Utc) },
                new() { Id = "b", UpdatedAt = new DateTime(2026, 5, 21, 9, 30, 0, DateTimeKind.Utc) },
            };

            board.Setup(x => x.GetJobPostingsList(true, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<AshbyJobPosting>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = listed
                 });

            var service = new AshbyVacancyService(board.Object);

            var result = await service.GetSummariesAsync(CancellationToken.None);

            result.HasData.Should().BeTrue();
            result.Data.Should().HaveCount(2);
            result.Data[0].Identifier.Should().Be("a");
            result.Data[0].SourceUpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero));
            result.Data[1].Identifier.Should().Be("b");
            result.Data[1].SourceUpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 21, 9, 30, 0, TimeSpan.Zero));
        }

        [TestMethod]
        public async Task GetSummariesAsync_DefaultUpdatedAtBecomesNull()
        {
            var board = new Mock<IAshbyJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobPostingsList(true, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<AshbyJobPosting>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = [new AshbyJobPosting { Id = "x" }] // UpdatedAt default
                 });

            var service = new AshbyVacancyService(board.Object);

            var result = await service.GetSummariesAsync(CancellationToken.None);

            result.Data!.Single().SourceUpdatedAt.Should().BeNull(
                because: "a missing source timestamp must fall through to 'fetch detail'");
        }

        [TestMethod]
        public async Task GetDetailsAsync_EmptyIds_DoesNotCallBoardService()
        {
            var board = new Mock<IAshbyJobBoardService>(MockBehavior.Strict);
            // No setup — strict mock will throw if anything is called.

            var service = new AshbyVacancyService(board.Object);

            var result = await service.GetDetailsAsync(Array.Empty<string>(), CancellationToken.None);

            result.Data.Should().BeEmpty();
            board.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GetDetailsAsync_ForwardsIdsToBoardService()
        {
            var board = new Mock<IAshbyJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobsByIdsAsync(It.Is<IReadOnlyCollection<string>>(c => c.SequenceEqual(new[] { "a", "b" })), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<AshbyJob>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = [new AshbyJob { Id = "a" }, new AshbyJob { Id = "b" }]
                 });

            var service = new AshbyVacancyService(board.Object);

            var result = await service.GetDetailsAsync(["a", "b"], CancellationToken.None);

            result.HasData.Should().BeTrue();
            result.Data.Should().HaveCount(2);
        }

        [TestMethod]
        public async Task GetDetailsAsync_WhenBoardReturnsFewerJobs_AddsDangerAlert()
        {
            var board = new Mock<IAshbyJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobsByIdsAsync(It.Is<IReadOnlyCollection<string>>(c => c.SequenceEqual(new[] { "a", "b" })), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<AshbyJob>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = [new AshbyJob { Id = "a" }]
                 });

            var service = new AshbyVacancyService(board.Object);

            var result = await service.GetDetailsAsync(["a", "b"], CancellationToken.None);

            result.Data.Should().ContainSingle();
            result.Alerts.Should().ContainSingle(alert => alert.AlertType == AlertType.Danger);
        }

        [TestMethod]
        public void AshbyJob_ISourceChangeSignal_ReturnsUtcOffsetWhenUpdatedAtIsSet()
        {
            var job = new AshbyJob { Id = "z", UpdatedAt = new DateTime(2026, 5, 22, 10, 0, 0, DateTimeKind.Utc) };

            ISourceChangeSignal signalled = job;

            signalled.SourceUpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero));
        }

        [TestMethod]
        public void AshbyJob_ISourceChangeSignal_ReturnsNullWhenUpdatedAtIsDefault()
        {
            var job = new AshbyJob { Id = "z" };

            ISourceChangeSignal signalled = job;

            signalled.SourceUpdatedAt.Should().BeNull();
        }
    }
}
