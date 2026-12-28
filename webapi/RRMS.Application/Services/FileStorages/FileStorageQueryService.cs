using RRMS.Application.Interfaces.Repositories.FileStorages;
using RRMS.Application.Interfaces.Services.FileStorages;
using RRMS.Application.Interfaces.Services.ObjectStorages;
using RRMS.Application.Models.FileStorages;
using RRMS.Domain.Exceptions;
using RRMS.Domain.Enums.FileStorage;
using RRMS.Domain.Entities;

namespace RRMS.Application.Services.FileStorages;

public class FileStorageQueryService : IFileStorageQueryService
{
    private readonly IFileStorageQueryRepository _fileStorageQueryRepository;
    private readonly IObjectStorageService _objectStorageService;

    public FileStorageQueryService(
        IFileStorageQueryRepository fileStorageQueryRepository,
        IObjectStorageService objectStorageService)
    {
        _fileStorageQueryRepository = fileStorageQueryRepository;
        _objectStorageService = objectStorageService;
    }

    public Task<GetFileUrlsResponseModel> GetPresignedDownloadUrlAsync(
        GetFileUrlsRequestModel model,
        CancellationToken cancellationToken = default)
    {
        return GetUrlAsync(model, cancellationToken);
    }

    public Task<GetFileUrlsResponseModel> GetPresignedViewUrlAsync(
        GetFileUrlsRequestModel model,
        CancellationToken cancellationToken = default)
    {
        return GetUrlAsync(model, cancellationToken);
    }

    private static void ValidatePermission(FileType fileType)
    {
        switch (fileType)
        {
            case FileType.UserAvatar:
            case FileType.RoomImage:
                return;

            default:
                throw new UnprocessableEntityException("File type is not supported");
        }
    }

    private async Task<GetFileUrlsResponseModel> GetUrlAsync(
        GetFileUrlsRequestModel model,
        CancellationToken cancellationToken)
    {
        var filesByFileId = model.Files
            .Where(e => e.FileId is not null && e.FileId != Guid.Empty)
            .ToDictionary(e => e.FileId!.Value);

        var filesByReferenceId = model.Files
            .Where(e => !string.IsNullOrWhiteSpace(e.ReferenceId))
            .ToDictionary(e => e.ReferenceId!);

        if (filesByFileId.Count == 0 && filesByReferenceId.Count == 0)
        {
            throw new UnprocessableEntityException("Provide a file ID or reference ID.");
        }

        IReadOnlyList<FileStorage> files = [];

        if (filesByFileId.Count > 0)
        {
            files = await _fileStorageQueryRepository.FindAllByConditionAsync(
                file => filesByFileId.Keys.Contains(file.Id),
                orderBy: [(file => file.Id, true)],
                cancellationToken: cancellationToken);
        }
        else if (filesByReferenceId.Count > 0)
        {
            files = await _fileStorageQueryRepository.FindAllByConditionAsync(
                file => filesByReferenceId.Keys.Contains(file.ReferenceId!),
                orderBy: [(file => file.ReferenceId, true), (file => file.Id, true)],
                cancellationToken: cancellationToken);
        }

        var result = new GetFileUrlsResponseModel();
        foreach (var file in files)
        {
            ValidatePermission(file.FileType);
            var now = DateTimeOffset.UtcNow;
            if (file.ExpiredAt <= now)
            {
                throw new UnprocessableEntityException("The file has expired.");
            }

            var temp = new GetFileUrlRequestModel();
            if (filesByFileId.TryGetValue(file.Id, out var temp1))
            {
                temp = temp1;
            }
            if (file.ReferenceId is not null && filesByReferenceId.TryGetValue(file.ReferenceId, out var temp2))
            {
                temp = temp2;
            }

            var urlLifeTime = temp.UrlLifeTime ?? (temp.IsOnlyViewed ? TimeSpan.FromHours(3) : TimeSpan.FromMinutes(15));
            var expiresAt = now.Add(urlLifeTime);
            if (file.ExpiredAt.HasValue && file.ExpiredAt.Value < expiresAt)
            {
                expiresAt = file.ExpiredAt.Value;
            }
            if (expiresAt <= now)
            {
                throw new UnprocessableEntityException("The file URL lifetime must be positive.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            var url = temp.IsOnlyViewed
                ? await _objectStorageService.GetPresignedViewUrlAsync(file.ObjectKey, expiresAt)
                : await _objectStorageService.GetPresignedDownloadUrlAsync(file.ObjectKey, expiresAt);

            cancellationToken.ThrowIfCancellationRequested();
            result.Files.Add(new GetFileUrlResponseModel
            {
                Id = file.Id,
                ReferenceId = file.ReferenceId,
                Url = url
            });
        }

        return result;
    }
}
