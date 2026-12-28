namespace RRMS.Application.Models.FileStorages;

public class GetFileUrlsRequestModel
{
    public List<GetFileUrlRequestModel> Files { get; init; } = [];
}

public class GetFileUrlRequestModel
{
    public Guid? FileId { get; init; }
    public string? ReferenceId { get; init; }
    public TimeSpan? UrlLifeTime { get; init; }
    public bool IsOnlyViewed { get; init; } = true;
}