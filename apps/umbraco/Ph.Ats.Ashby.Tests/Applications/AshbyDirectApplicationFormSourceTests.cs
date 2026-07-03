using FluentAssertions;
using Moq;
using Ph.Ats.Ashby.Models;
using Ph.Ats.Ashby.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.Import.Ats.Ashby.EasyApply;
using Ph.Rest;

namespace Ph.Ats.Ashby.Tests.Applications
{
    [TestClass]
    public sealed class AshbyDirectApplicationFormSourceTests
    {
        [TestMethod]
        public async Task GetFormSourceDataAsync_ThrowsKeyNotFound_WhenAshbyReturnsJobBoardNotFound()
        {
            var formService = new Mock<IAshbyFormService>(MockBehavior.Strict);
            formService
                .Setup(x => x.GetJobForm("missing-job", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResponseWrapper<AshbyJobForm>
                {
                    Success = false,
                    ErrorMessage = "job_board_not_found"
                });
            var source = new AshbyDirectApplicationFormSource(formService.Object);

            var act = () => source.GetFormSourceDataAsync(new ApplicationFormSourceRequest
                {
                    JobId = "missing-job",
                    LanguageCode = "en-GB"
                }, CancellationToken.None);

            await act.Should().ThrowAsync<KeyNotFoundException>();
        }
    }
}
