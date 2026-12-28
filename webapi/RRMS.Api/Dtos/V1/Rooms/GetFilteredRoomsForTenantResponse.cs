using RRMS.Api.Dtos.Common;
using RRMS.Api.Dtos.V1.Addresses;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Rooms;
using RRMS.Application.Models.Users;

namespace RRMS.Api.Dtos.V1.Rooms;

public class GetFilteredRoomsForTenantResponse : FilterResponse<GetFilteredRoomsForTenantResponseItem>
{
    public static GetFilteredRoomsForTenantResponse FromModel(FilterResult<GetFilteredRoomsForTenantResponseItemModel> result) => new()
    {
        Items = [.. result.Items.Select(GetFilteredRoomsForTenantResponseItem.FromModel)],
        CurrentPage = result.CurrentPage,
        ItemsPerPage = result.ItemsPerPage,
        TotalItems = result.TotalItems,
        TotalPages = result.TotalPages
    };
}

public class GetFilteredRoomsForTenantResponseItem
{
    public Guid Id { get; init; }
    public string Name { get; init; } = null!;
    public string? Description { get; init; }
    public decimal Charge { get; init; }
    public bool HasWifi { get; init; }
    public bool HasAirConditioner { get; init; }
    public float AverageRating { get; init; }
    public bool IsAvailable { get; init; }
    public GetAddressLineDetailsResponse AddressLine { get; init; } = null!;
    public GetLandlordInfoResponse LandlordInfo { get; init; } = null!;
    public GetRoomImageResponse? DefaultImage { get; init; }

    public static GetFilteredRoomsForTenantResponseItem FromModel(GetFilteredRoomsForTenantResponseItemModel model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Description = model.Description,
        Charge = model.Charge,
        HasWifi = model.HasWifi,
        HasAirConditioner = model.HasAirConditioner,
        AverageRating = model.AverageRating,
        IsAvailable = model.IsAvailable,
        AddressLine = GetAddressLineDetailsResponse.FromModel(model.AddressLine),
        LandlordInfo = GetLandlordInfoResponse.FromModel(model.LandlordInfo),
        DefaultImage = model.DefaultImage is null ? null : GetRoomImageResponse.FromModel(model.DefaultImage)
    };
}

public class GetLandlordInfoResponse
{
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? AvatarUrl { get; init; }

    public static GetLandlordInfoResponse FromModel(GetLandlordInfoResponseModel model) => new()
    {
        FirstName = model.FirstName,
        LastName = model.LastName,
        AvatarUrl = model.AvatarUrl
    };
}

public class GetRoomImageResponse
{
    public Guid Id { get; init; }
    public string? Description { get; init; }
    public bool IsDefault { get; init; }
    public int OrderNumber { get; init; }
    public string? Url { get; init; }

    public static GetRoomImageResponse FromModel(GetRoomImageResponseModel model) => new()
    {
        Id = model.Id,
        Description = model.Description,
        IsDefault = model.IsDefault,
        OrderNumber = model.OrderNumber,
        Url = model.Url
    };
}
