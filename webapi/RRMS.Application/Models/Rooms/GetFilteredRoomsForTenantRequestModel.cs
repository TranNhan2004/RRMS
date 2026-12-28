using RRMS.Application.Models.Addresses;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Users;

namespace RRMS.Application.Models.Rooms;

public class GetFilteredRoomsForTenantRequestModel : FilterQuery<GetFilteredRoomsForTenantResponseItemModel>
{
    public override FilterQueryMap<GetFilteredRoomsForTenantResponseItemModel> GetFilterQueryMap() =>
        new FilterQueryMap<GetFilteredRoomsForTenantResponseItemModel>()
            .Map("name", x => x.Name)
            .Map("description", x => x.Description)
            .Map("charge", x => x.Charge)
            .Map("hasWifi", x => x.HasWifi)
            .Map("hasAirConditioner", x => x.HasAirConditioner)
            .Map("averageRating", x => x.AverageRating)
            .Map("isAvailable", x => x.IsAvailable)
            .Map("landlordFirstName", x => x.LandlordInfo.FirstName)
            .Map("landlordLastName", x => x.LandlordInfo.LastName)
            .Map("provinceName", x => x.AddressLine.ProvinceName)
            .Map("wardName", x => x.AddressLine.WardName)
            .Map("addressLineDetails", x => x.AddressLine.AddressLineDetails)
            .Map("id", x => x.Id);
}

public class GetFilteredRoomsForTenantResponseItemModel
{
    public Guid Id { get; init; }
    public string Name { get; init; } = null!;
    public string? Description { get; init; }
    public decimal Charge { get; init; }
    public bool HasWifi { get; init; }
    public bool HasAirConditioner { get; init; }
    public float AverageRating { get; init; } = 0.0f;
    public bool IsAvailable { get; init; }
    public GetAddressLineDetailsResponseModel AddressLine { get; init; } = null!;
    public GetLandlordInfoResponseModel LandlordInfo { get; init; } = null!;
    public GetRoomImageResponseModel? DefaultImage { get; init; }
}