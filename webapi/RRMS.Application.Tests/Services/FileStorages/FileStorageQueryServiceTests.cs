using System.Linq.Expressions;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Repositories.FileStorages;
using RRMS.Application.Interfaces.Services.ObjectStorages;
using RRMS.Application.Models.FileStorages;
using RRMS.Application.Services.FileStorages;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.FileStorage;
using RRMS.Domain.Exceptions;
using Xunit;

namespace RRMS.Application.Tests.Services.FileStorages;

public class FileStorageQueryServiceTests
{
    [Fact]
    public async Task GetPresignedViewUrlAsync_ShouldReturnAllUrls_WhenReferenceHasMultipleFiles()
    {
        // Arrange
        var files = new List<FileStorage>
        {
            new()
            {
                Id = Guid.NewGuid(),
                ObjectKey = "first",
                ReferenceId = "room",
                FileType = FileType.RoomImage
            },
            new()
            {
                Id = Guid.NewGuid(),
                ObjectKey = "second",
                ReferenceId = "room",
                FileType = FileType.RoomImage
            }
        };
        var repository = new Mock<IFileStorageQueryRepository>();
        repository.Setup(x => x.FindAllByConditionAsync(It.IsAny<Expression<Func<FileStorage, bool>>>(), null,
                It.IsAny<IReadOnlyList<(Expression<Func<FileStorage, object?>>, bool)>>(), null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(files);
        var storage = new Mock<IObjectStorageService>();
        storage.Setup(x => x.GetPresignedViewUrlAsync(It.IsAny<string>(), It.IsAny<DateTimeOffset>()))
            .ReturnsAsync((string key, DateTimeOffset _) => $"view/{key}");
        var service = new FileStorageQueryService(repository.Object, storage.Object);

        // Act
        var result = await service.GetPresignedViewUrlAsync(new GetFileUrlsRequestModel
        {
            Files = [new GetFileUrlRequestModel
            {
                ReferenceId = "room"
            }]
        });

        // Assert
        result.Files.Should().HaveCount(2);
        result.Files.Select(x => (x.Id, x.ReferenceId, x.Url)).Should().Equal(
            (files[0].Id, "room", "view/first"), (files[1].Id, "room", "view/second"));
        storage.Verify(x => x.GetPresignedViewUrlAsync(It.IsAny<string>(), It.IsAny<DateTimeOffset>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetPresignedDownloadUrlAsync_ShouldReturnEmptyFiles_WhenNoFilesMatch()
    {
        // Arrange
        var repository = new Mock<IFileStorageQueryRepository>();
        repository.Setup(x => x.FindAllByConditionAsync(It.IsAny<Expression<Func<FileStorage, bool>>>(), null,
                It.IsAny<IReadOnlyList<(Expression<Func<FileStorage, object?>>, bool)>>(), null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<FileStorage>());
        var storage = new Mock<IObjectStorageService>();
        var service = new FileStorageQueryService(repository.Object, storage.Object);

        // Act
        var result = await service.GetPresignedDownloadUrlAsync(new GetFileUrlsRequestModel
        {
            Files = [new GetFileUrlRequestModel
            {
                ReferenceId = "missing",
                IsOnlyViewed = false
            }]
        });

        // Assert
        result.Files.Should().BeEmpty();
        storage.Verify(x => x.GetPresignedDownloadUrlAsync(It.IsAny<string>(), It.IsAny<DateTimeOffset>()), Times.Never);
    }

    [Fact]
    public async Task GetPresignedDownloadUrlAsync_ShouldGenerateFreshUrl_WhenCalledRepeatedly()
    {
        // Arrange
        var file = new FileStorage
        {
            Id = Guid.NewGuid(),
            ObjectKey = "file",
            FileType = FileType.UserAvatar
        };
        var repository = new Mock<IFileStorageQueryRepository>();
        repository.Setup(x => x.FindAllByConditionAsync(It.IsAny<Expression<Func<FileStorage, bool>>>(), null,
                It.IsAny<IReadOnlyList<(Expression<Func<FileStorage, object?>>, bool)>>(), null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { file });
        var storage = new Mock<IObjectStorageService>();
        storage.SetupSequence(x => x.GetPresignedDownloadUrlAsync("file", It.IsAny<DateTimeOffset>()))
            .ReturnsAsync("first").ReturnsAsync("second");
        var service = new FileStorageQueryService(repository.Object, storage.Object);
        var request = new GetFileUrlsRequestModel
        {
            Files = [new GetFileUrlRequestModel
            {
                FileId = file.Id,
                IsOnlyViewed = false
            }]
        };

        // Act
        var first = await service.GetPresignedDownloadUrlAsync(request);
        var second = await service.GetPresignedDownloadUrlAsync(request);

        // Assert
        first.Files.Should().ContainSingle().Which.Url.Should().Be("first");
        second.Files.Should().ContainSingle().Which.Url.Should().Be("second");
        storage.Verify(x => x.GetPresignedDownloadUrlAsync("file", It.IsAny<DateTimeOffset>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetPresignedViewUrlAsync_ShouldThrow_WhenFileHasExpired()
    {
        // Arrange
        var file = new FileStorage
        {
            Id = Guid.NewGuid(),
            ObjectKey = "expired",
            FileType = FileType.UserAvatar,
            ExpiredAt = DateTimeOffset.UtcNow.AddMinutes(-1)
        };
        var repository = new Mock<IFileStorageQueryRepository>();
        repository.Setup(x => x.FindAllByConditionAsync(It.IsAny<Expression<Func<FileStorage, bool>>>(), null,
                It.IsAny<IReadOnlyList<(Expression<Func<FileStorage, object?>>, bool)>>(), null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { file });
        var storage = new Mock<IObjectStorageService>();
        var service = new FileStorageQueryService(repository.Object, storage.Object);

        // Act
        var action = () => service.GetPresignedViewUrlAsync(new GetFileUrlsRequestModel
        {
            Files = [new GetFileUrlRequestModel
            {
                FileId = file.Id
            }]
        });

        // Assert
        await action.Should().ThrowAsync<UnprocessableEntityException>();
        storage.Verify(x => x.GetPresignedViewUrlAsync(It.IsAny<string>(), It.IsAny<DateTimeOffset>()), Times.Never);
    }
}
