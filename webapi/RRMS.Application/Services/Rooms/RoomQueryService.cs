using RRMS.Application.Interfaces.Repositories.Rooms;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Interfaces.Services.FileStorages;
using RRMS.Application.Interfaces.Services.Rooms;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.FileStorages;
using RRMS.Application.Models.Rooms;

namespace RRMS.Application.Services.Rooms;

public class RoomQueryService : IRoomQueryService
{
    private readonly IRoomQueryRepository _roomQueryRepository;
    private readonly IFileStorageQueryService _fileStorageQueryService;


    public RoomQueryService(
        IRoomQueryRepository roomQueryRepository,
        IFileStorageQueryService fileStorageQueryService)
    {
        _roomQueryRepository = roomQueryRepository;
        _fileStorageQueryService = fileStorageQueryService;
    }

    public async Task<FilterResult<GetFilteredRoomsForTenantResponseItemModel>> GetFilteredRoomsForTenantAsync(
        GetFilteredRoomsForTenantRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var result = await _roomQueryRepository.FindFilteredRoomsForTenantAsync(request, cancellationToken);
        var images = result.Items.Where(item => item.DefaultImage is not null).Select(item => item.DefaultImage!).ToList();
        if (images.Count == 0)
        {
            return result;
        }

        var files = await _fileStorageQueryService.GetPresignedViewUrlAsync(new GetFileUrlsRequestModel
        {
            Files = images.Select(image => new GetFileUrlRequestModel
            {
                ReferenceId = image.Id.ToString(),
                UrlLifeTime = TimeSpan.FromHours(6),
                IsOnlyViewed = true
            }).ToList()
        }, cancellationToken);

        var urls = files.Files.Where(file => file.ReferenceId is not null)
            .GroupBy(file => file.ReferenceId!)
            .ToDictionary(group => group.Key, group => group.First().Url);

        foreach (var image in images)
        {
            if (urls.TryGetValue(image.Id.ToString(), out var url))
            {
                image.Url = url;
            }
        }

        return result;
    }
}
