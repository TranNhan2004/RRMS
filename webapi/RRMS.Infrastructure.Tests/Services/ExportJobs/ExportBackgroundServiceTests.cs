using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Services.Exports;
using RRMS.Application.Models.Exports;
using RRMS.Application.Exceptions.Background;
using RRMS.Infrastructure.Services.ExportJobs;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.ExportJobs;

public class ExportBackgroundServiceTests
{
    [Fact]
    public async Task ProcessAsync_ShouldDispatchJob_WhenExactlyOneHandlerMatches()
    {
        // Arrange
        var job = new ExportJobModel
        {
            JobId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FileName = "a",
            Data = new object()
        };
        var handler = new Mock<IExportJobHandler>();
        handler.Setup(x => x.CanHandle(job)).Returns(true);
        var fileId = Guid.NewGuid();
        handler.Setup(x => x.HandleAsync(job, CancellationToken.None)).ReturnsAsync(new ExportJobResultModel
        {
            FileId = fileId
        });
        var logger = new Mock<Serilog.ILogger>();
        var service = new ExportBackgroundHandler(new[] { handler.Object }, logger.Object);

        // Act
        await service.HandleAsync(job, CancellationToken.None);

        // Assert
        handler.Verify(x => x.HandleAsync(job, CancellationToken.None), Times.Once);
        logger.Verify(x => x.Information("Export job {ExportJobId} completed with file {FileId}", job.JobId, fileId), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_ShouldRejectJob_WhenNoHandlerMatches()
    {
        // Arrange
        var job = new ExportJobModel
        {
            JobId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FileName = "a",
            Data = new object()
        };
        var service = new ExportBackgroundHandler(Array.Empty<IExportJobHandler>(), Serilog.Log.Logger);

        // Act
        var action = () => service.HandleAsync(job, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<NonRetryableBackgroundException>();
    }
}
