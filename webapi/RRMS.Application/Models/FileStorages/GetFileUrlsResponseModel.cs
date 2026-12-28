namespace RRMS.Application.Models.FileStorages;

public class GetFileUrlsResponseModel
{
    public List<GetFileUrlResponseModel> Files { get; init; } = [];
}

public class GetFileUrlResponseModel
{
    public Guid Id { get; init; }
    public string? ReferenceId { get; init; }
    public string Url { get; init; } = null!;
}
