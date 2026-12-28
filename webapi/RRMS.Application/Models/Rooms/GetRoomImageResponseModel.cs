namespace RRMS.Application.Models.Rooms;

public class GetRoomImageResponseModel
{
    public Guid Id { get; init; }
    public string? Description { get; init; }
    public bool IsDefault { get; init; }
    public int OrderNumber { get; init; }
    public string? Url { get; set; }
}