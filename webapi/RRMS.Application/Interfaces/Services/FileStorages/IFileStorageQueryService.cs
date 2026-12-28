using RRMS.Application.Models.FileStorages;

namespace RRMS.Application.Interfaces.Services.FileStorages;

public interface IFileStorageQueryService
{
    Task<GetFileUrlsResponseModel> GetPresignedDownloadUrlAsync(GetFileUrlsRequestModel model, CancellationToken cancellationToken = default);
    Task<GetFileUrlsResponseModel> GetPresignedViewUrlAsync(GetFileUrlsRequestModel model, CancellationToken cancellationToken = default);
}
