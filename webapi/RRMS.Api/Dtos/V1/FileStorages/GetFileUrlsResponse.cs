using RRMS.Application.Models.FileStorages;

namespace RRMS.Api.Dtos.V1.FileStorages;

public class GetFileUrlsResponse
{
    public List<GetFileUrlResponse> Files { get; init; } = [];

    public static GetFileUrlsResponse FromModel(GetFileUrlsResponseModel model) => new()
    {
        Files = [.. model.Files.Select(GetFileUrlResponse.FromModel)]
    };
}

public class GetFileUrlResponse
{
    public Guid Id { get; init; }
    public string Url { get; init; } = null!;

    public static GetFileUrlResponse FromModel(GetFileUrlResponseModel model) => new()
    {
        Id = model.Id,
        Url = model.Url
    };
}