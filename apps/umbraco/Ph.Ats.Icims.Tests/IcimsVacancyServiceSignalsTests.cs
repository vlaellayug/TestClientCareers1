using System.Net;
using FluentAssertions;
using Moq;
using Ph.Ats.Icims.Models;
using Ph.Ats.Icims.Services;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.Import.Ats.Icims;
using Ph.Rest;

namespace Ph.Ats.Icims.Tests
{
    /// <summary>
    /// Verifies the summary-skip wiring on <see cref="IcimsVacancyService"/>: that summaries project the
    /// source-side <see cref="IcimsJobSearchResult.UpdatedDate"/> offset through to <see cref="JobChangeSignal.SourceUpdatedAt"/>,
    /// that the details-by-ids path forwards to the board service correctly, and that the empty-ids short-circuit
    /// avoids making any external calls.
    /// </summary>
    [TestClass]
    public class IcimsVacancyServiceSignalsTests
    {
        [TestMethod]
        public async Task GetSummariesAsync_ProjectsUpdatedDateAsUtcOffset()
        {
            var board = new Mock<IIcimsJobBoardService>(MockBehavior.Strict);
            var listed = new List<IcimsJobSearchResult>
            {
                new() { Id = 1, UpdatedDate = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero) },
                new() { Id = 2, UpdatedDate = new DateTimeOffset(2026, 5, 21, 9, 30, 0, TimeSpan.Zero) },
            };

            board.Setup(x => x.GetJobSearchResults(It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<IcimsJobSearchResult>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = listed
                 });

            var service = new IcimsVacancyService(board.Object);

            var result = await service.GetSummariesAsync(CancellationToken.None);

            result.HasData.Should().BeTrue();
            result.Data.Should().HaveCount(2);
            result.Data[0].Identifier.Should().Be("1");
            result.Data[0].SourceUpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero));
            result.Data[1].Identifier.Should().Be("2");
            result.Data[1].SourceUpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 21, 9, 30, 0, TimeSpan.Zero));
        }

        [TestMethod]
        public async Task GetSummariesAsync_MissingUpdatedDateBecomesNull()
        {
            var board = new Mock<IIcimsJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobSearchResults(It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<IcimsJobSearchResult>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = [new IcimsJobSearchResult { Id = 99, UpdatedDate = null }]
                 });

            var service = new IcimsVacancyService(board.Object);

            var result = await service.GetSummariesAsync(CancellationToken.None);

            result.Data!.Single().SourceUpdatedAt.Should().BeNull(
                because: "a missing source timestamp must fall through to 'fetch detail'");
        }

        [TestMethod]
        public async Task GetSummariesAsync_BoardServiceFailure_AddsDangerAlert()
        {
            var board = new Mock<IIcimsJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobSearchResults(It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<IcimsJobSearchResult>>
                 {
                     Success = false,
                     StatusCode = HttpStatusCode.BadGateway,
                     ErrorMessage = "iCIMS portal unreachable",
                 });

            var service = new IcimsVacancyService(board.Object);

            var result = await service.GetSummariesAsync(CancellationToken.None);

            result.HasData.Should().BeFalse();
            result.Alerts.Should().ContainSingle(alert => alert.AlertType == AlertType.Danger);
        }

        [TestMethod]
        public async Task GetDetailsAsync_EmptyIds_DoesNotCallBoardService()
        {
            var board = new Mock<IIcimsJobBoardService>(MockBehavior.Strict);
            // No setup — strict mock will throw if anything is called.

            var service = new IcimsVacancyService(board.Object);

            var result = await service.GetDetailsAsync(Array.Empty<string>(), CancellationToken.None);

            result.Data.Should().BeEmpty();
            board.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GetDetailsAsync_ForwardsIdsToBoardService()
        {
            var board = new Mock<IIcimsJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobsByIdsAsync(It.Is<IReadOnlyCollection<string>>(c => c.SequenceEqual(new[] { "1", "2" })), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<IcimsJob>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = [new IcimsJob { Id = 1 }, new IcimsJob { Id = 2 }]
                 });

            var service = new IcimsVacancyService(board.Object);

            var result = await service.GetDetailsAsync(["1", "2"], CancellationToken.None);

            result.HasData.Should().BeTrue();
            result.Data.Should().HaveCount(2);
        }

        [TestMethod]
        public async Task GetDetailsAsync_WhenBoardReturnsFewerJobs_AddsDangerAlert()
        {
            var board = new Mock<IIcimsJobBoardService>(MockBehavior.Strict);
            board.Setup(x => x.GetJobsByIdsAsync(It.Is<IReadOnlyCollection<string>>(c => c.SequenceEqual(new[] { "1", "2" })), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new ResponseWrapper<List<IcimsJob>>
                 {
                     Success = true,
                     StatusCode = HttpStatusCode.OK,
                     Model = [new IcimsJob { Id = 1 }]
                 });

            var service = new IcimsVacancyService(board.Object);

            var result = await service.GetDetailsAsync(["1", "2"], CancellationToken.None);

            result.Data.Should().ContainSingle();
            result.Alerts.Should().ContainSingle(alert => alert.AlertType == AlertType.Danger);
        }

        [TestMethod]
        public void IcimsJob_ISourceChangeSignal_ForwardsUpdatedDate()
        {
            var job = new IcimsJob { Id = 1, UpdatedDate = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero) };

            ISourceChangeSignal signalled = job;

            signalled.SourceUpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero));
        }

        [TestMethod]
        public void IcimsJob_ISourceChangeSignal_ReturnsNullWhenUpdatedDateMissing()
        {
            var job = new IcimsJob { Id = 1, UpdatedDate = null };

            ISourceChangeSignal signalled = job;

            signalled.SourceUpdatedAt.Should().BeNull();
        }

        [TestMethod]
        public void IcimsDateTimeOffsetConverter_ParsesIcimsFormat()
        {
            var json = "{\"updateddate\":\"2026-05-22 10:00 AM\"}";

            var job = System.Text.Json.JsonSerializer.Deserialize<IcimsJob>(json);

            job!.UpdatedDate.Should().Be(new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero));
        }

        [TestMethod]
        public void IcimsDateTimeOffsetConverter_ReturnsNullForUnparseableInput()
        {
            var json = "{\"updateddate\":\"not-a-date\"}";

            var job = System.Text.Json.JsonSerializer.Deserialize<IcimsJob>(json);

            job!.UpdatedDate.Should().BeNull();
        }

        [TestMethod]
        public void IcimsDateTimeOffsetConverter_ReturnsNullForEmptyString()
        {
            var json = "{\"updateddate\":\"\"}";

            var job = System.Text.Json.JsonSerializer.Deserialize<IcimsJob>(json);

            job!.UpdatedDate.Should().BeNull();
        }
    }
}
