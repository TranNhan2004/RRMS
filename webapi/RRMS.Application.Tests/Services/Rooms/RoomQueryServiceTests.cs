using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Repositories.Rooms;
using RRMS.Application.Interfaces.Services.FileStorages;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.FileStorages;
using RRMS.Application.Models.Rooms;
using RRMS.Application.Services.Rooms;
using Xunit;

namespace RRMS.Application.Tests.Services.Rooms;

public class RoomQueryServiceTests
{
    [Fact]
    public async Task GetFilteredRoomsForTenantAsync_ShouldResolveDefaultImagesInOneRequest_WhenImagesExist()
    {
        // Arrange
        var imageId = Guid.NewGuid();
        var request = new GetFilteredRoomsForTenantRequestModel();
        var result = new FilterResult<GetFilteredRoomsForTenantResponseItemModel>
        {
            Items = [new GetFilteredRoomsForTenantResponseItemModel { DefaultImage = new GetRoomImageResponseModel { Id = imageId } }]
        };
        var repository = new Mock<IRoomQueryRepository>();
        repository.Setup(x => x.FindFilteredRoomsForTenantAsync(request, It.IsAny<CancellationToken>())).ReturnsAsync(result);
        var storage = new Mock<IFileStorageQueryService>();
        storage.Setup(x => x.GetPresignedViewUrlAsync(It.IsAny<GetFileUrlsRequestModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetFileUrlsResponseModel
            {
                Files = [new GetFileUrlResponseModel { ReferenceId = imageId.ToString(), Url = "view-url" }]
            });
        var service = new RoomQueryService(repository.Object, storage.Object);

        // Act
        var actual = await service.GetFilteredRoomsForTenantAsync(request);

        // Assert
        actual.Items[0].DefaultImage!.Url.Should().Be("view-url");
        storage.Verify(x => x.GetPresignedViewUrlAsync(It.Is<GetFileUrlsRequestModel>(m =>
            m.Files.Count == 1 && m.Files[0].ReferenceId == imageId.ToString() &&
            m.Files[0].UrlLifeTime == TimeSpan.FromHours(6) && m.Files[0].IsOnlyViewed), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetFilteredRoomsForTenantAsync_ShouldSkipStorage_WhenNoImagesExist()
    {
        // Arrange
        var request = new GetFilteredRoomsForTenantRequestModel();
        var result = new FilterResult<GetFilteredRoomsForTenantResponseItemModel>
        {
            Items = [new GetFilteredRoomsForTenantResponseItemModel()]
        };
        var repository = new Mock<IRoomQueryRepository>();
        repository.Setup(x => x.FindFilteredRoomsForTenantAsync(request, It.IsAny<CancellationToken>())).ReturnsAsync(result);
        var storage = new Mock<IFileStorageQueryService>();
        var service = new RoomQueryService(repository.Object, storage.Object);

        // Act
        var actual = await service.GetFilteredRoomsForTenantAsync(request);

        // Assert
        actual.Items.Should().ContainSingle().Which.DefaultImage.Should().BeNull();
        storage.Verify(x => x.GetPresignedViewUrlAsync(It.IsAny<GetFileUrlsRequestModel>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Fact]
    public async Task GetFilteredRoomsForTenantAsync_ShouldPropagateStorageFailure_WhenUrlGenerationFails()
    {
        // Arrange
        var request = new GetFilteredRoomsForTenantRequestModel();
        var repository = new Mock<IRoomQueryRepository>();
        repository.Setup(x => x.FindFilteredRoomsForTenantAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilterResult<GetFilteredRoomsForTenantResponseItemModel>
            {
                Items = [new GetFilteredRoomsForTenantResponseItemModel { DefaultImage = new GetRoomImageResponseModel { Id = Guid.NewGuid() } }]
            });
        var storage = new Mock<IFileStorageQueryService>();
        storage.Setup(x => x.GetPresignedViewUrlAsync(It.IsAny<GetFileUrlsRequestModel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Storage failed"));
        var service = new RoomQueryService(repository.Object, storage.Object);

        // Act
        var action = () => service.GetFilteredRoomsForTenantAsync(request);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
